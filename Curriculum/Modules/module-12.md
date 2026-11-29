# Module 12: Microservices & Event-Driven Architecture

Welcome to **Module 12**! In this capstone module, you will learn how enterprise systems scale by decomposing monolithic workflows into asynchronous, event-driven architectures.

---

## 1. Concept: Event-Driven Systems & Transactional Outbox

1. **Domain Events vs Integration Events**:
   - Domain Event: Internal to BudgetFlow (e.g., `TransactionCreatedDomainEvent`).
   - Integration Event: Sent across service boundaries to external systems (e.g. Audit Service, Notification Service, Tax Calculation Service).
2. **The Dual-Write Problem**:
   If you save to the database and then publish to RabbitMQ/Kafka, what happens if the network drops or the server crashes between the two calls? You get lost messages or data corruption!
3. **The Transactional Outbox Pattern**:
   Save both the business entity (`Transaction`) and an `OutboxMessage` record in the **same atomic database transaction**. A separate background worker reads unprocessed outbox entries, publishes them to the message broker, and marks them processed. Guaranteed at-least-once delivery!

---

## 2. Small Example: Outbox Entity & Dispatcher

```csharp
public record OutboxMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string EventType { get; init; } = string.Empty;
    public string Payload { get; init; } = string.Empty;
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
    public DateTime? ProcessedOnUtc { get; set; }
}

public async Task RecordWithOutboxAsync(BudgetFlowDbContext db, Transaction transaction)
{
    using var tx = await db.Database.BeginTransactionAsync();

    db.Transactions.Add(transaction);

    var integrationEvent = new TransactionCreatedIntegrationEvent(
        transaction.Id, transaction.Amount, transaction.Date, transaction.CategoryId);

    db.Set<OutboxMessage>().Add(new OutboxMessage
    {
        EventType = nameof(TransactionCreatedIntegrationEvent),
        Payload = JsonSerializer.Serialize(integrationEvent)
    });

    await db.SaveChangesAsync();
    await tx.CommitAsync();
}
```

---

## 3. The BudgetFlow Exercise

1. Define a `TransactionCreatedIntegrationEvent` immutable record.
2. Define the `OutboxMessage` entity and configure it in your `DbContext`.
3. In your transaction creation pipeline, write the outbox record within the same transaction.
4. Implement an `OutboxDispatcher` background service that polls for pending outbox messages, simulates publishing to a message broker, and marks them as processed.

---

## 4. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-12")`.
Congratulations on completing the entire BudgetFlow curriculum!
