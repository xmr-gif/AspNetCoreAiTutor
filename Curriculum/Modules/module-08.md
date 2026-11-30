# Module 8: SOLID Principles & Clean Architecture

Welcome to **Module 8**! As software projects grow, putting database logic, file uploads, emails, and business rules directly inside controllers leads to bloated, fragile, and un-testable "spaghetti" code. 

In this module, we master the **5 SOLID Principles** invented by Robert C. Martin (Uncle Bob) and refined by enterprise architects, using real-world case studies and architectural refactoring for BudgetFlow.

---

## 1. Single Responsibility Principle (SRP)
> *"Une classe ne doit avoir qu'une seule responsabilité, donc une seule raison de changer."* — Robert C. Martin (Uncle Bob, 2000)

### The Tom & Jerry Analogy
Imagine a one-man band: one musician trying to play the violin, trumpet, drums, and cello simultaneously. It looks chaotic and falls apart at the slightest mistake. In code, stuffing authentication, database queries, file uploads, logging, and emails into one class (or controller) creates a maintenance nightmare.

### The Problem: The "God Controller" Anti-Pattern
Consider registering a student with photo upload and confirmation email:
```csharp
// ❌ BAD: StudentController does EVERYTHING
public class StudentController : Controller
{
    public IActionResult Register(StudentRegisterViewModel model)
    {
        // 1. Check authentication
        // 2. Insert into database
        // 3. Security-check and upload photo
        // 4. Write audit log to file
        // 5. Send confirmation email via SMTP
    }
}
```
If SMTP server settings change, the `StudentController` changes. If the database schema changes, the `StudentController` changes. If photo validation changes, `StudentController` changes. That is **5 reasons to change**!

### The Clean Solution
Ask the golden question for every class: **"What is the single role of this class?"** If your answer uses the word "AND", divide the class:
- `IUserService` / `IAuthService`: Handles authentication checks.
- `IStudentRepository`: Handles database persistence.
- `IFileManager`: Handles file uploads and MIME type validation.
- `ILoggerService`: Writes audit logs.
- `IEmailSender`: Dispatches SMTP emails.
- `StudentController`: Simply orchestrates the flow.

> **Clean Code Tip (Uncle Bob, Clean Code Episode 3):**
> *"How big should a function be? Four lines is okay, maybe five. Six... okay. Ten is way too big."* 
> SRP applies to methods too: decompose long methods into focused, descriptive 4-to-5 line functions.

---

## 2. Open / Closed Principle (OCP)
> *"Open for extension, closed for modification. Protégez-vous contre les changements que vous savez probables."*

A software artifact should be open for extension (adding new features), but closed for modification (not rewriting tested, stable code).

### Case Study: Player Movement Logger
```csharp
// ❌ BAD: Modifying stable code whenever a new sport is added
public class PlayerMovementLogger
{
    public void LogMovement(string sportType)
    {
        if (sportType == "soccer") Console.WriteLine("Player Runs");
        else if (sportType == "basketball") Console.WriteLine("Player Dribbles");
        else if (sportType == "tennis") Console.WriteLine("Player hits the ball");
        // Adding 'rugby' requires modifying this tested, stable method!
    }
}
```

```csharp
// ✅ GOOD: Closed for modification, Open for extension via Polymorphism
public interface ISport
{
    void LogMovement();
}

public class Soccer : ISport { public void LogMovement() => Console.WriteLine("Player Runs"); }
public class Basketball : ISport { public void LogMovement() => Console.WriteLine("Player Dribbles"); }
public class Tennis : ISport { public void LogMovement() => Console.WriteLine("Player hits the ball"); }
public class Rugby : ISport { public void LogMovement() => Console.WriteLine("Player tackles"); } // New! Zero modification to existing code!

public class PlayerMovementLogger
{
    public void LogMovement(ISport sport) => sport.LogMovement();
}
```

### Real-World Example: Student Card Privileges System (EHEI University)
A university issues multi-purpose cards with different privileges:
- `CarteBibliotheque` (Library privileges: Borrow books, access digital library)
- `CarteSoccer` (Sports privileges: Pitch booking, locker access)
- `CarteBuvette` (Cafeteria privileges: Meal discounts, balance reloads)

Instead of hardcoding card checks in the `Etudiant` class with multiple properties and `if/else` checks:
```csharp
public interface ICarte
{
    IEnumerable<string> Privileges { get; }
}

public class Etudiant
{
    public string Nom { get; set; } = string.Empty;
    public IList<ICarte> Cartes { get; set; } = new List<ICarte>();

    public void AfficherPrivileges()
    {
        foreach (var carte in Cartes)
        {
            foreach (var privilege in carte.Privileges)
            {
                Console.WriteLine($"- {privilege}");
            }
        }
    }
}
```
Now you can introduce `CarteTransport` or `CarteLaboratoire` without touching `Etudiant`!

---

## 3. Liskov Substitution Principle (LSP)
> *"Les sous-classes doivent pouvoir être substituées à leur classe de base sans altérer le comportement du système."* — Barbara Liskov (MIT)

### The Classic Anti-Pattern: Can a Penguin Fly?
```csharp
public class Bird
{
    public virtual void Fly() => Console.WriteLine("I can fly");
}

public class Duck : Bird { }

public class Penguin : Bird
{
    public override void Fly() => throw new NotSupportedException("Penguins cannot fly!"); // ❌ Violates LSP!
}
```
Calling `makeABirdFly(new Penguin())` crashes at runtime with an exception! Throwing exceptions from inherited methods or leaving methods empty is a major symptom of broken inheritance.

### The Correct Hierarchy
Separate capabilities cleanly:
```csharp
public abstract class Bird
{
    public abstract void Eat();
}

public abstract class FlyingBird : Bird
{
    public abstract void Fly();
}

public class Duck : FlyingBird
{
    public override void Eat() => Console.WriteLine("Duck eats seeds");
    public override void Fly() => Console.WriteLine("Duck flies south");
}

public class Penguin : Bird
{
    public override void Eat() => Console.WriteLine("Penguin eats fish");
    // Penguin does not inherit Fly() at all — LSP preserved!
}
```

### Geometry Example: 2D vs 3D Shapes
A `Cylinder` is not simply a `Circle`. It has volume, while a `Square` has perimeter:
- `Shape` (Base)
  - `Shape2D` (Defines `CalculerSurface()`, `CalculerPerimetre()`)
    - `Square`, `Rectangle`, `Circle`
  - `Shape3D` (Defines `CalculerSurface()`, `CalculerVolume()`)
    - `Cylinder`, `Sphere`, `Cube`

---

## 4. Interface Segregation Principle (ISP)
> *"Les interfaces doivent être définies par rôle et non par type. Divisez les grandes interfaces en petites interfaces spécialisées."*

Clients should never be forced to depend on methods they do not use.

### Case Study: Zoo Application (Animals & Plants)
We start with a zoo app managing `Chien`, `Cheval`, and `Lion`. We create:
```csharp
// ❌ BAD: Fat interface
public interface IAnimal
{
    void Manger();
    void Marcher();
    void Boire();
}
```
Next, management asks to track botanical gardens and measure water consumption for `Plante`. If `Plante` implements `IAnimal`, it is forced to implement `Marcher()`! A walking tree?

### The ISP Solution: Role-Based Interfaces
Split by capability:
```csharp
public interface IElement { } // Marker interface for unified collections
public interface IManger : IElement { void Manger(); }
public interface IMarcher : IElement { void Marcher(); }
public interface IBoire : IElement { void Boire(); }

public class Plante : IBoire
{
    public void Boire() => Console.WriteLine("Plant absorbs water");
}

public class Lion : IManger, IMarcher, IBoire
{
    public void Manger() => Console.WriteLine("Lion eats meat");
    public void Marcher() => Console.WriteLine("Lion walks");
    public void Boire() => Console.WriteLine("Lion drinks water");
}
```
Now each class implements *only* what it actually does.

---

## 5. Dependency Inversion Principle (DIP)
> *"Les modules de haut niveau ne doivent pas dépendre des modules de bas niveau. Tous deux doivent dépendre d'abstractions."*
> **Abstraction + Dependency Injection = Couplage Faible (Loose Coupling)**

### The Knotted Rope Analogy: Tight vs Loose Coupling
If Class `Car` directly instantiates `new MoteurDiesel()`, they are tied together with an unbreakable knot:
```csharp
// ❌ BAD: Tight Coupling & Hardcoded Instantiation
public class Car
{
    public MoteurDiesel Moteur { get; set; }

    public Car()
    {
        this.Moteur = new MoteurDiesel(power: 120); // Car knows the concrete class and constructor!
    }
}
```
If we want a `Car` with a gasoline engine (`MoteurEssence`) or electric engine (`MoteurElectrique`), we are forced to rewrite `Car`!

### The DIP Solution: Constructor Injection via Abstraction
```csharp
// 1. Abstraction
public interface IMoteur
{
    int Puissance { get; }
    void Demarrer();
}

public class MoteurDiesel : IMoteur
{
    public int Puissance { get; init; } = 120;
    public void Demarrer() => Console.WriteLine("Diesel engine rumbles");
}

public class MoteurEssence : IMoteur
{
    public int Puissance { get; init; } = 150;
    public void Demarrer() => Console.WriteLine("Gasoline engine revs");
}

// 2. High-Level Class depends ONLY on IMoteur
public class Car(IMoteur moteur)
{
    public IMoteur Moteur { get; } = moteur;

    public void Drive()
    {
        Moteur.Demarrer();
        Console.WriteLine("Car is in motion");
    }
}

// 3. Composition Root (Program.cs / Dependency Injection Container)
builder.Services.AddScoped<IMoteur, MoteurEssence>();
builder.Services.AddScoped<Car>();
```
Now `Car` works with *any* engine, and unit testing is trivial with mock engines!

---

## 6. The Architect's Challenge: Train Composition
A train consists of different wagons connected together:
- `Head` (Front engine: `<HHHH`, Rear engine: `HHHH>`)
- `Passenger` (`|OOOO|`)
- `Restaurant` (`|hThT|`)
- `Cargo` (Empty: `|____|`, Full: `|^^^^|`)

```csharp
public interface IWagon
{
    string Render(bool isFirst, bool isLast);
}

public class PassengerWagon : IWagon
{
    public string Render(bool isFirst, bool isLast) => "|OOOO|";
}

public class RestaurantWagon : IWagon
{
    public string Render(bool isFirst, bool isLast) => "|hThT|";
}

public class HeadWagon : IWagon
{
    public string Render(bool isFirst, bool isLast) => isFirst ? "<HHHH" : "HHHH>";
}
```
```csharp
// Train("HPRP") => <HHHH::|OOOO|::|hThT|::|OOOO|
public class Train
{
    private readonly List<IWagon> _wagons = new();

    public Train(string specification)
    {
        // Parse specification string and assemble wagons using Factory / Polymorphism
    }

    public string Print() => string.Join("::", _wagons.Select((w, i) => w.Render(i == 0, i == _wagons.Count - 1)));
}
```

---

## 7. The BudgetFlow Exercise

1. **Refactor Repositories & Services with DIP**:
   - Define `ITransactionRepository` and `ITransactionService` interfaces.
   - Inject `ITransactionRepository` into `TransactionService` via constructor injection.
2. **Apply SRP to Controllers**:
   - Ensure `TransactionsController` only handles HTTP request validation and views. Move business calculations (category totals, budget overruns) into `TransactionService`.
3. **Apply OCP to Financial Export**:
   - Create an `IExportStrategy` interface with `CsvExportStrategy` and `JsonExportStrategy` to export transactions without modifying the export engine.
4. **Register with Correct DI Lifetimes**:
   - Use `AddScoped<ITransactionRepository, TransactionRepository>()` and `AddScoped<ITransactionService, TransactionService>()` in `Program.cs`.

---

## 8. Verification

Submit your code or run in your project, then call `check_exercise(moduleId: "module-08")`.
