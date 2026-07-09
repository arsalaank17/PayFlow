using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;

namespace PayFlow.Api.Services;

public class DynamoIdempotencyStore : IIdempotencyStore
{
    public const string TableName = "IdempotencyKeys";

    private readonly IAmazonDynamoDB _db;

    public DynamoIdempotencyStore(IAmazonDynamoDB db) => _db = db;

    public async Task<string?> GetAsync(string key)
    {
        var response = await _db.GetItemAsync(new GetItemRequest
        {
            TableName = TableName,
            Key = new Dictionary<string, AttributeValue> { ["Key"] = new() { S = key } },
            // Strongly consistent so a fast retry can't read a stale "missing" state.
            ConsistentRead = true
        });

        // On a miss the SDK returns a null Item, so guard before reading it.
        var item = response.Item;
        return item is not null && item.TryGetValue("Response", out var value) ? value.S : null;
    }

    public async Task SaveAsync(string key, string response)
    {
        await _db.PutItemAsync(new PutItemRequest
        {
            TableName = TableName,
            Item = new Dictionary<string, AttributeValue>
            {
                ["Key"] = new() { S = key },
                ["Response"] = new() { S = response }
            }
        });
    }

    /// <summary>Creates the idempotency table if it doesn't exist (local/dev).</summary>
    public static async Task EnsureTableAsync(IAmazonDynamoDB db)
    {
        var existing = await db.ListTablesAsync();
        if (existing.TableNames.Contains(TableName))
            return;

        await db.CreateTableAsync(new CreateTableRequest
        {
            TableName = TableName,
            AttributeDefinitions = new List<AttributeDefinition>
            {
                new() { AttributeName = "Key", AttributeType = ScalarAttributeType.S }
            },
            KeySchema = new List<KeySchemaElement>
            {
                new() { AttributeName = "Key", KeyType = KeyType.HASH }
            },
            BillingMode = BillingMode.PAY_PER_REQUEST
        });
    }
}
