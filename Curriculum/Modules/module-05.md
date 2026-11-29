# Module 5: Data Access with EF Core & Migrations

Welcome to **Module 5**! Until now, transactions were kept in memory. Now we integrate persistent storage using **Entity Framework Core**, Code-First migrations, and proper relational database constraints.

---

## 1. Concept: EF Core Architecture & Best Practices

1. **`DbContext`**: Represents a session with the database, exposing `DbSet<T>` properties for querying and saving data.
2. **Fluent API & `IEntityTypeConfiguration<T>`**:
   Separate domain entity classes from database-specific mapping code:
   ```csharp
   public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
   {
       public void Configure(EntityTypeBuilder<Transaction> builder)
       {
           builder.HasKey(t => t.Id);
           builder.Property(t => t.Amount).HasPrecision(18, 2);
           builder.Property(t => t.Description).HasMaxLength(150).IsRequired();
           builder.HasOne(t => t.Category).WithMany(c => c.Transactions).HasForeignKey(t => t.CategoryId);
       }
   }
   ```
3. **Reproducible Migrations**:
   Track schema evolution in version control:
   ```bash
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

---

## 2. Small Example: DbContext Configuration

```csharp
public class BudgetFlowDbContext(DbContextOptions<BudgetFlowDbContext> options) : DbContext(options)
{
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelModelBuilder modelBuilder)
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

## 3. The BudgetFlow Exercise

1. Create `BudgetFlowDbContext` with `DbSet<Transaction>` and `DbSet<Category>`.
2. Map the entities using Fluent API configurations (set `HasPrecision(18, 2)` for financial amounts and configure the foreign key relationship).
3. Register the DbContext in `Program.cs` (e.g. `opt.UseSqlite("Data Source=budgetflow.db")`).
4. Generate the initial migration and ensure seeded categories are created.

---

## 4. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-05")`.
