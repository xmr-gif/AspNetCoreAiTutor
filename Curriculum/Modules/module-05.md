# Module 5: Data Access – From ADO.NET to EF Core & Migrations

Welcome to **Module 5**! Until now, transactions were kept in memory. Real-world financial systems require bulletproof persistence in a relational database.

In this module, we examine the evolution of data access in .NET: starting from foundational **ADO.NET** (connected mode & SQL injection defense) to modern **Entity Framework Core** with Code-First migrations.

---

## 1. The Foundation: ADO.NET (Connected Mode)

Before ORMs existed, .NET applications communicated directly with databases via **ADO.NET**. Understanding ADO.NET gives you deep insight into how connection pooling, commands, and readers operate beneath EF Core.

### The Core ADO.NET Objects
1. **`SqlConnection` (or `SqliteConnection`)**: 
   - Manages the physical connection to the database.
   - Always wrap in a `using` statement (or `await using`) to ensure the connection is closed and returned to the pool immediately, even if an exception occurs.
2. **`SqlCommand`**:
   - Represents the SQL statement to execute.
   - Methods:
     - `ExecuteNonQuery()`: For `INSERT`, `UPDATE`, `DELETE` (returns number of rows affected).
     - `ExecuteReader()`: For `SELECT` (returns a streaming `SqlDataReader`).
     - `ExecuteScalar()`: For single value queries (e.g., `SELECT COUNT(*)` or `SELECT SCOPE_IDENTITY()`).
3. **`SqlDataReader`**:
   - High-performance, forward-only stream of rows.
   - Iterate using `while (await reader.ReadAsync())` and retrieve columns using `reader.GetString()`, `reader.GetDecimal()`, or `reader["ColumnName"]`.

### 🛡️ SQL Injection Defense: Parameterized Queries
**Never concatenate user input directly into SQL strings:**
```csharp
// ❌ CATASTROPHIC RISK: SQL Injection!
// If input is: ' OR '1'='1 --
string sql = $"SELECT * FROM Users WHERE Email = '{inputEmail}' AND Password = '{inputPassword}'";
```
An attacker typing `' OR '1'='1` bypasses authentication entirely!

**Always use parameterized queries:**
```csharp
// ✅ SECURE: Database treats parameters strictly as data values, not executable code
using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();

const string query = """
    INSERT INTO Transactions (Description, Amount, CategoryId, CreatedAt)
    VALUES (@Description, @Amount, @CategoryId, @CreatedAt);
""";

using var command = new SqlCommand(query, connection);
command.Parameters.AddWithValue("@Description", model.Description);
command.Parameters.AddWithValue("@Amount", model.Amount);
command.Parameters.AddWithValue("@CategoryId", model.CategoryId);
command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);

await command.ExecuteNonQueryAsync();
```

---

## 2. The Modern Era: Entity Framework Core (EF Core)

While ADO.NET is blazingly fast, writing manual SQL strings, mapping columns by hand, and tracking schema changes becomes error-prone. **EF Core** is Microsoft's high-performance Object-Relational Mapper (ORM) that automates mapping, tracking, and schema migrations.

### Core EF Core Architecture
1. **`DbContext`**: Represents a database session and Unit of Work, exposing `DbSet<T>` properties.
2. **Fluent API & `IEntityTypeConfiguration<T>`**:
   Separate entity definitions from database mappings:
   ```csharp
   public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
   {
       public void Configure(EntityTypeBuilder<Transaction> builder)
       {
           builder.HasKey(t => t.Id);
           builder.Property(t => t.Amount).HasPrecision(18, 2); // Critical for financial math!
           builder.Property(t => t.Description).HasMaxLength(150).IsRequired();
           builder.HasOne(t => t.Category)
                  .WithMany(c => c.Transactions)
                  .HasForeignKey(t => t.CategoryId);
       }
   }
   ```
3. **Reproducible Migrations**:
   Track database schema evolution in version control:
   ```bash
   dotnet ef migrations add InitialBudgetFlowSchema
   dotnet ef database update
   ```

---

## 3. Entity Framework Core: Code-First Relationships

When designing enterprise domain models, Entity Framework Core maps object-oriented relationships into relational foreign keys:

### 1. One-to-Many (`1..*`)
A Category contains many Transactions; each Transaction belongs to one Category:
```csharp
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}

public class Transaction
{
    public int Id { get; set; }
    public int CategoryId { get; set; } // Foreign Key convention
    public Category Category { get; set; } = null!; // Navigation property
}
```

### 2. One-to-One (`1..1`)
A Transaction has exactly one `ReceiptMetadata`; a `ReceiptMetadata` belongs to one Transaction:
```csharp
public class ReceiptMetadata
{
    public int Id { get; set; }
    public int TransactionId { get; set; }
    public Transaction Transaction { get; set; } = null!;
    public string FilePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
}
```

### 3. Many-to-Many with Payload ("Entité Porteuse")
A Transaction can have multiple Tags (e.g., `#Vacation`, `#TaxDeductible`), and a Tag can tag multiple Transactions. When the join table requires extra data (e.g., `AllocationPercentage`, `AssignedAt`), create an explicit join entity:
```csharp
public class TransactionTag
{
    public int TransactionId { get; set; }
    public Transaction Transaction { get; set; } = null!;

    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;

    public decimal AllocationPercentage { get; set; } = 100.0m;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
```

---

## 4. Concurrency Management (Concurrence Optimiste)

In high-concurrency financial systems, what happens if **User A** and **User B** read the same account balance ($1,000) simultaneously and submit competing withdrawals?
- **Last In Wins (Default)**: User B silently overwrites User A's changes. Disastrous for financial records!
- **Optimistic Concurrency**: Reject User B's update if the record was modified by User A after User B read it.

### Implementing Optimistic Concurrency with `[Timestamp]`
In EF Core, decorate a `byte[]` property with `[Timestamp]` (rowversion):
```csharp
public class Account
{
    public int Id { get; set; }
    public decimal Balance { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
```

When saving changes, catch `DbUpdateConcurrencyException`:
```csharp
try
{
    await db.SaveChangesAsync();
}
catch (DbUpdateConcurrencyException ex)
{
    // Concurrency conflict detected!
    var entry = ex.Entries.Single();
    var databaseValues = await entry.GetDatabaseValuesAsync();
    
    // Choose resolution strategy: Client Wins, Database Wins, or notify user
    throw new InvalidOperationException("This record was modified by another user. Please reload.");
}
```

---

## 5. Small Example: DbContext Configuration

```csharp
public class BudgetFlowDbContext(DbContextOptions<BudgetFlowDbContext> options) : DbContext(options)
{
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BudgetFlowDbContext).Assembly);

        // Seed default categories
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Groceries", Icon = "cart" },
            new Category { Id = 2, Name = "Housing", Icon = "home" },
            new Category { Id = 3, Name = "Income / Salary", Icon = "cash" }
        );
    }
}
```

---

## 6. The BudgetFlow Exercise

1. **Implement ADO.NET Raw Health Check**:
   - Write a helper or repository method using `SqlConnection` / `SqliteConnection` and `SqlCommand` to query the database version or table row count safely using parameterized SQL.
2. **Configure EF Core Relationships & Concurrency**:
   - Create `BudgetFlowDbContext` with `DbSet<Transaction>`, `DbSet<Category>`, and `DbSet<TransactionTag>`.
   - Apply Fluent API configuration setting `HasPrecision(18, 2)` for amounts and configure a `[Timestamp]` RowVersion token for optimistic concurrency.
3. **Register in `Program.cs`**:
   - Register the DbContext (e.g. `builder.Services.AddDbContext<BudgetFlowDbContext>(opt => opt.UseSqlite("Data Source=budgetflow.db"))`).
4. **Generate Migration**:
   - Run `dotnet ef migrations add InitialCreate` and execute the schema update.

---

## 7. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-05")`.
