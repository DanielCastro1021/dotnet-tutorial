# Entity Framework Core

## Overview

Entity Framework Core (EF Core) is a modern object-relational mapping (ORM) framework for .NET. This guide covers database modeling, migrations, querying, and advanced features for data access in .NET applications.

## Getting Started with EF Core

### Installation and Setup

```xml
<!-- Add to .csproj file -->
<PackageReference Include="Microsoft.EntityFrameworkCore" Version="8.0.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="8.0.0" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="8.0.0" />
```

### Basic DbContext Configuration

```csharp
// Models
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public Category Category { get; set; } = null!;
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<ProductTag> ProductTags { get; set; } = new List<ProductTag>();
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int? ParentCategoryId { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public Category? ParentCategory { get; set; }
    public ICollection<Category> SubCategories { get; set; } = new List<Category>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Customer
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public CustomerAddress? Address { get; set; }
}

public class CustomerAddress
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;

    // Navigation property
    public Customer Customer { get; set; } = null!;
}

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string Notes { get; set; } = string.Empty;

    // Navigation properties
    public Customer Customer { get; set; } = null!;
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice => Quantity * UnitPrice;

    // Navigation properties
    public Order Order { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#000000";

    // Navigation properties
    public ICollection<ProductTag> ProductTags { get; set; } = new List<ProductTag>();
}

public class ProductTag
{
    public int ProductId { get; set; }
    public int TagId { get; set; }

    // Navigation properties
    public Product Product { get; set; } = null!;
    public Tag Tag { get; set; } = null!;
}

public enum OrderStatus
{
    Pending = 0,
    Processing = 1,
    Shipped = 2,
    Delivered = 3,
    Cancelled = 4
}

// DbContext
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Product> Products { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<CustomerAddress> CustomerAddresses { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<ProductTag> ProductTags { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Product configuration
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Price).HasColumnType("decimal(18,2)");

            // Indexes
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.CategoryId);
            entity.HasIndex(e => e.IsActive);

            // Relationships
            entity.HasOne(e => e.Category)
                  .WithMany(e => e.Products)
                  .HasForeignKey(e => e.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Category configuration
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);

            // Self-referencing relationship
            entity.HasOne(e => e.ParentCategory)
                  .WithMany(e => e.SubCategories)
                  .HasForeignKey(e => e.ParentCategoryId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasIndex(e => e.ParentCategoryId);
        });

        // Customer configuration
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Phone).HasMaxLength(20);

            // Indexes
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Phone);
        });

        // CustomerAddress configuration (One-to-One)
        modelBuilder.Entity<CustomerAddress>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Street).IsRequired().HasMaxLength(200);
            entity.Property(e => e.City).IsRequired().HasMaxLength(100);
            entity.Property(e => e.State).IsRequired().HasMaxLength(50);
            entity.Property(e => e.ZipCode).IsRequired().HasMaxLength(10);
            entity.Property(e => e.Country).IsRequired().HasMaxLength(50);

            // One-to-One relationship
            entity.HasOne(e => e.Customer)
                  .WithOne(e => e.Address)
                  .HasForeignKey<CustomerAddress>(e => e.CustomerId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Order configuration
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Status).HasConversion<int>();
            entity.Property(e => e.Notes).HasMaxLength(1000);

            // Relationships
            entity.HasOne(e => e.Customer)
                  .WithMany(e => e.Orders)
                  .HasForeignKey(e => e.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            entity.HasIndex(e => e.CustomerId);
            entity.HasIndex(e => e.OrderDate);
            entity.HasIndex(e => e.Status);
        });

        // OrderItem configuration
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18,2)");

            // Relationships
            entity.HasOne(e => e.Order)
                  .WithMany(e => e.OrderItems)
                  .HasForeignKey(e => e.OrderId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Product)
                  .WithMany(e => e.OrderItems)
                  .HasForeignKey(e => e.ProductId)
                  .OnDelete(DeleteBehavior.Restrict);

            // Indexes
            entity.HasIndex(e => new { e.OrderId, e.ProductId }).IsUnique();
        });

        // Tag configuration
        modelBuilder.Entity<Tag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Color).HasMaxLength(7);

            // Indexes
            entity.HasIndex(e => e.Name).IsUnique();
        });

        // ProductTag configuration (Many-to-Many)
        modelBuilder.Entity<ProductTag>(entity =>
        {
            entity.HasKey(e => new { e.ProductId, e.TagId });

            entity.HasOne(e => e.Product)
                  .WithMany(e => e.ProductTags)
                  .HasForeignKey(e => e.ProductId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Tag)
                  .WithMany(e => e.ProductTags)
                  .HasForeignKey(e => e.TagId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Seed data
        SeedData(modelBuilder);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        // Seed categories
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Electronics", Description = "Electronic devices and accessories" },
            new Category { Id = 2, Name = "Clothing", Description = "Apparel and fashion items" },
            new Category { Id = 3, Name = "Books", Description = "Books and publications" },
            new Category { Id = 4, Name = "Home & Garden", Description = "Home improvement and garden items" }
        );

        // Seed products
        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, Name = "Laptop", Description = "High-performance laptop", Price = 999.99m, CategoryId = 1 },
            new Product { Id = 2, Name = "T-Shirt", Description = "Cotton t-shirt", Price = 19.99m, CategoryId = 2 },
            new Product { Id = 3, Name = "Programming Book", Description = "Learn C# programming", Price = 49.99m, CategoryId = 3 }
        );

        // Seed tags
        modelBuilder.Entity<Tag>().HasData(
            new Tag { Id = 1, Name = "New", Color = "#28a745" },
            new Tag { Id = 2, Name = "Sale", Color = "#dc3545" },
            new Tag { Id = 3, Name = "Featured", Color = "#007bff" }
        );
    }
}
```

### Service Registration

```csharp
// Program.cs
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));

    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
        options.LogTo(Console.WriteLine, LogLevel.Information);
    }
});

// Alternative: Using connection factory for connection pooling
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});
```

## Database Migrations

### Creating and Managing Migrations

```bash
# Add migration
dotnet ef migrations add InitialCreate

# Update database
dotnet ef database update

# Add new migration for changes
dotnet ef migrations add AddProductTags

# Update to specific migration
dotnet ef database update AddProductTags

# Remove last migration (if not applied)
dotnet ef migrations remove

# Generate SQL script
dotnet ef migrations script

# Generate SQL script for specific range
dotnet ef migrations script InitialCreate AddProductTags
```

### Migration Configuration

```csharp
// Custom migration with data seeding
public partial class AddProductCategories : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                ParentCategoryId = table.Column<int>(type: "int", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Categories", x => x.Id);
                table.ForeignKey(
                    name: "FK_Categories_Categories_ParentCategoryId",
                    column: x => x.ParentCategoryId,
                    principalTable: "Categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        // Seed initial data
        migrationBuilder.InsertData(
            table: "Categories",
            columns: new[] { "Id", "Name", "Description", "IsActive" },
            values: new object[,]
            {
                { 1, "Electronics", "Electronic devices and accessories", true },
                { 2, "Clothing", "Apparel and fashion items", true },
                { 3, "Books", "Books and publications", true }
            });

        migrationBuilder.CreateIndex(
            name: "IX_Categories_Name",
            table: "Categories",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Categories_ParentCategoryId",
            table: "Categories",
            column: "ParentCategoryId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Categories");
    }
}
```

## Repository Pattern

### Generic Repository

```csharp
// Generic repository interface
public interface IRepository<TEntity> where TEntity : class
{
    Task<TEntity?> GetByIdAsync(int id);
    Task<IEnumerable<TEntity>> GetAllAsync();
    Task<IEnumerable<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate);
    Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate);
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate);
    Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null);

    Task<TEntity> AddAsync(TEntity entity);
    Task<IEnumerable<TEntity>> AddRangeAsync(IEnumerable<TEntity> entities);
    Task UpdateAsync(TEntity entity);
    Task UpdateRangeAsync(IEnumerable<TEntity> entities);
    Task DeleteAsync(TEntity entity);
    Task DeleteRangeAsync(IEnumerable<TEntity> entities);
    Task DeleteByIdAsync(int id);
}

// Generic repository implementation
public class Repository<TEntity> : IRepository<TEntity> where TEntity : class
{
    protected readonly ApplicationDbContext _context;
    protected readonly DbSet<TEntity> _dbSet;

    public Repository(ApplicationDbContext context)
    {
        _context = context;
        _dbSet = context.Set<TEntity>();
    }

    public virtual async Task<TEntity?> GetByIdAsync(int id)
    {
        return await _dbSet.FindAsync(id);
    }

    public virtual async Task<IEnumerable<TEntity>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public virtual async Task<IEnumerable<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate)
    {
        return await _dbSet.Where(predicate).ToListAsync();
    }

    public virtual async Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate)
    {
        return await _dbSet.FirstOrDefaultAsync(predicate);
    }

    public virtual async Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate)
    {
        return await _dbSet.AnyAsync(predicate);
    }

    public virtual async Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null)
    {
        return predicate == null
            ? await _dbSet.CountAsync()
            : await _dbSet.CountAsync(predicate);
    }

    public virtual async Task<TEntity> AddAsync(TEntity entity)
    {
        var entry = await _dbSet.AddAsync(entity);
        return entry.Entity;
    }

    public virtual async Task<IEnumerable<TEntity>> AddRangeAsync(IEnumerable<TEntity> entities)
    {
        await _dbSet.AddRangeAsync(entities);
        return entities;
    }

    public virtual Task UpdateAsync(TEntity entity)
    {
        _dbSet.Update(entity);
        return Task.CompletedTask;
    }

    public virtual Task UpdateRangeAsync(IEnumerable<TEntity> entities)
    {
        _dbSet.UpdateRange(entities);
        return Task.CompletedTask;
    }

    public virtual Task DeleteAsync(TEntity entity)
    {
        _dbSet.Remove(entity);
        return Task.CompletedTask;
    }

    public virtual Task DeleteRangeAsync(IEnumerable<TEntity> entities)
    {
        _dbSet.RemoveRange(entities);
        return Task.CompletedTask;
    }

    public virtual async Task DeleteByIdAsync(int id)
    {
        var entity = await GetByIdAsync(id);
        if (entity != null)
        {
            await DeleteAsync(entity);
        }
    }
}

// Specific repository interfaces
public interface IProductRepository : IRepository<Product>
{
    Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId);
    Task<IEnumerable<Product>> GetActiveProductsAsync();
    Task<Product?> GetProductWithCategoryAsync(int id);
    Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm);
    Task<(IEnumerable<Product> Products, int TotalCount)> GetPagedProductsAsync(int page, int pageSize, string? category = null);
}

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> GetOrderWithItemsAsync(int id);
    Task<IEnumerable<Order>> GetOrdersByCustomerAsync(int customerId);
    Task<IEnumerable<Order>> GetOrdersByStatusAsync(OrderStatus status);
    Task<decimal> GetTotalSalesAsync(DateTime startDate, DateTime endDate);
}

// Specific repository implementations
public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId)
    {
        return await _dbSet
            .Where(p => p.CategoryId == categoryId && p.IsActive)
            .Include(p => p.Category)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Product>> GetActiveProductsAsync()
    {
        return await _dbSet
            .Where(p => p.IsActive)
            .Include(p => p.Category)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Product?> GetProductWithCategoryAsync(int id)
    {
        return await _dbSet
            .Include(p => p.Category)
            .Include(p => p.ProductTags)
                .ThenInclude(pt => pt.Tag)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm)
    {
        return await _dbSet
            .Where(p => p.IsActive &&
                       (p.Name.Contains(searchTerm) || p.Description.Contains(searchTerm)))
            .Include(p => p.Category)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<(IEnumerable<Product> Products, int TotalCount)> GetPagedProductsAsync(
        int page, int pageSize, string? category = null)
    {
        var query = _dbSet.Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(p => p.Category.Name == category);
        }

        var totalCount = await query.CountAsync();

        var products = await query
            .Include(p => p.Category)
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (products, totalCount);
    }
}

public class OrderRepository : Repository<Order>, IOrderRepository
{
    public OrderRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Order?> GetOrderWithItemsAsync(int id)
    {
        return await _dbSet
            .Include(o => o.Customer)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<IEnumerable<Order>> GetOrdersByCustomerAsync(int customerId)
    {
        return await _dbSet
            .Where(o => o.CustomerId == customerId)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<Order>> GetOrdersByStatusAsync(OrderStatus status)
    {
        return await _dbSet
            .Where(o => o.Status == status)
            .Include(o => o.Customer)
            .Include(o => o.OrderItems)
            .OrderBy(o => o.OrderDate)
            .ToListAsync();
    }

    public async Task<decimal> GetTotalSalesAsync(DateTime startDate, DateTime endDate)
    {
        return await _dbSet
            .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate &&
                       o.Status != OrderStatus.Cancelled)
            .SumAsync(o => o.TotalAmount);
    }
}
```

### Unit of Work Pattern

```csharp
public interface IUnitOfWork : IDisposable
{
    IProductRepository Products { get; }
    IOrderRepository Orders { get; }
    IRepository<Customer> Customers { get; }
    IRepository<Category> Categories { get; }

    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IDbContextTransaction? _transaction;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
        Products = new ProductRepository(_context);
        Orders = new OrderRepository(_context);
        Customers = new Repository<Customer>(_context);
        Categories = new Repository<Category>(_context);
    }

    public IProductRepository Products { get; }
    public IOrderRepository Orders { get; }
    public IRepository<Customer> Customers { get; }
    public IRepository<Category> Categories { get; }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _transaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}

// Service registration
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
```

## Advanced Querying

### Complex LINQ Queries

```csharp
public class ProductService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ProductAnalyticsDto> GetProductAnalyticsAsync(int productId)
    {
        // Complex query with multiple joins and aggregations
        var analytics = await _unitOfWork.Products
            .FindAsync(p => p.Id == productId)
            .ContinueWith(async task =>
            {
                var products = await task;
                var product = products.FirstOrDefault();

                if (product == null) return null;

                // Get order statistics
                var orderStats = await _unitOfWork.Orders
                    .GetOrdersByStatusAsync(OrderStatus.Delivered)
                    .ContinueWith(async ordersTask =>
                    {
                        var orders = await ordersTask;
                        return orders
                            .SelectMany(o => o.OrderItems)
                            .Where(oi => oi.ProductId == productId)
                            .GroupBy(oi => oi.ProductId)
                            .Select(g => new
                            {
                                TotalQuantitySold = g.Sum(oi => oi.Quantity),
                                TotalRevenue = g.Sum(oi => oi.TotalPrice),
                                AverageOrderQuantity = g.Average(oi => oi.Quantity),
                                OrderCount = g.Count()
                            })
                            .FirstOrDefault();
                    });

                var stats = await orderStats;

                return new ProductAnalyticsDto
                {
                    ProductId = productId,
                    ProductName = product.Name,
                    TotalQuantitySold = stats?.TotalQuantitySold ?? 0,
                    TotalRevenue = stats?.TotalRevenue ?? 0,
                    AverageOrderQuantity = stats?.AverageOrderQuantity ?? 0,
                    OrderCount = stats?.OrderCount ?? 0
                };
            });

        return await analytics;
    }

    public async Task<IEnumerable<ProductSalesDto>> GetTopSellingProductsAsync(int count)
    {
        using var context = new ApplicationDbContext(/* options */);

        // Raw SQL query for complex aggregation
        var topProducts = await context.Database
            .SqlQueryRaw<ProductSalesDto>(@"
                SELECT TOP(@count)
                    p.Id as ProductId,
                    p.Name as ProductName,
                    SUM(oi.Quantity) as TotalQuantitySold,
                    SUM(oi.TotalPrice) as TotalRevenue,
                    COUNT(DISTINCT o.Id) as OrderCount
                FROM Products p
                INNER JOIN OrderItems oi ON p.Id = oi.ProductId
                INNER JOIN Orders o ON oi.OrderId = o.Id
                WHERE o.Status = {0}
                GROUP BY p.Id, p.Name
                ORDER BY SUM(oi.Quantity) DESC",
                (int)OrderStatus.Delivered)
            .ToListAsync();

        return topProducts;
    }

    public async Task<IEnumerable<Product>> GetProductsWithDynamicFilteringAsync(ProductFilterDto filter)
    {
        var query = _unitOfWork.Products.GetAllAsync().Result.AsQueryable();

        // Dynamic filtering
        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            query = query.Where(p => p.Name.Contains(filter.Name));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(p => p.Price >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= filter.MaxPrice.Value);
        }

        if (filter.IsActive.HasValue)
        {
            query = query.Where(p => p.IsActive == filter.IsActive.Value);
        }

        if (filter.Tags != null && filter.Tags.Any())
        {
            query = query.Where(p => p.ProductTags.Any(pt => filter.Tags.Contains(pt.Tag.Name)));
        }

        // Dynamic sorting
        query = filter.SortBy?.ToLower() switch
        {
            "name" => filter.SortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "price" => filter.SortDescending ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price),
            "created" => filter.SortDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => query.OrderBy(p => p.Name)
        };

        // Pagination
        if (filter.Page > 0 && filter.PageSize > 0)
        {
            query = query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize);
        }

        return query.ToList();
    }
}

// DTOs
public class ProductAnalyticsDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int TotalQuantitySold { get; set; }
    public decimal TotalRevenue { get; set; }
    public double AverageOrderQuantity { get; set; }
    public int OrderCount { get; set; }
}

public class ProductSalesDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int TotalQuantitySold { get; set; }
    public decimal TotalRevenue { get; set; }
    public int OrderCount { get; set; }
}

public class ProductFilterDto
{
    public string? Name { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? IsActive { get; set; }
    public List<string>? Tags { get; set; }
    public string? SortBy { get; set; }
    public bool SortDescending { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
```

### Raw SQL and Stored Procedures

```csharp
public class ReportingService
{
    private readonly ApplicationDbContext _context;

    public ReportingService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<MonthlySalesReport>> GetMonthlySalesReportAsync(int year)
    {
        // Raw SQL query
        var results = await _context.Database
            .SqlQueryRaw<MonthlySalesReport>(@"
                SELECT
                    MONTH(o.OrderDate) as Month,
                    YEAR(o.OrderDate) as Year,
                    COUNT(o.Id) as OrderCount,
                    SUM(o.TotalAmount) as TotalSales,
                    AVG(o.TotalAmount) as AverageOrderValue
                FROM Orders o
                WHERE YEAR(o.OrderDate) = {0} AND o.Status != {1}
                GROUP BY YEAR(o.OrderDate), MONTH(o.OrderDate)
                ORDER BY MONTH(o.OrderDate)",
                year, (int)OrderStatus.Cancelled)
            .ToListAsync();

        return results;
    }

    public async Task<int> ExecuteStoredProcedureAsync(string customerEmail)
    {
        // Execute stored procedure
        var parameters = new[]
        {
            new SqlParameter("@CustomerEmail", customerEmail),
            new SqlParameter("@ProcessedCount", SqlDbType.Int) { Direction = ParameterDirection.Output }
        };

        await _context.Database.ExecuteSqlRawAsync(
            "EXEC ProcessCustomerOrders @CustomerEmail, @ProcessedCount OUTPUT",
            parameters);

        return (int)parameters[1].Value;
    }

    public async Task<bool> UpdateProductPricesAsync(decimal percentageIncrease)
    {
        try
        {
            var rowsAffected = await _context.Database.ExecuteSqlRawAsync(@"
                UPDATE Products
                SET Price = Price * (1 + {0} / 100.0),
                    UpdatedAt = GETUTCDATE()
                WHERE IsActive = 1",
                percentageIncrease);

            return rowsAffected > 0;
        }
        catch
        {
            return false;
        }
    }
}

public class MonthlySalesReport
{
    public int Month { get; set; }
    public int Year { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalSales { get; set; }
    public decimal AverageOrderValue { get; set; }
}
```

## Performance Optimization

### Query Optimization Techniques

```csharp
public class OptimizedProductService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;

    public OptimizedProductService(ApplicationDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<IEnumerable<Product>> GetProductsOptimizedAsync()
    {
        // Use AsNoTracking for read-only queries
        return await _context.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Include(p => p.Category)
            .Select(p => new Product
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                Category = new Category
                {
                    Id = p.Category.Id,
                    Name = p.Category.Name
                }
            })
            .ToListAsync();
    }

    public async Task<Product?> GetProductWithSelectiveLoadingAsync(int id)
    {
        // Load related data selectively
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product != null)
        {
            // Load category separately if needed
            await _context.Entry(product)
                .Reference(p => p.Category)
                .LoadAsync();

            // Load tags only if needed
            await _context.Entry(product)
                .Collection(p => p.ProductTags)
                .Query()
                .Include(pt => pt.Tag)
                .LoadAsync();
        }

        return product;
    }

    public async Task<IEnumerable<Product>> GetProductsWithCachingAsync(int categoryId)
    {
        var cacheKey = $"products_category_{categoryId}";

        if (_cache.TryGetValue(cacheKey, out IEnumerable<Product> cachedProducts))
        {
            return cachedProducts;
        }

        var products = await _context.Products
            .AsNoTracking()
            .Where(p => p.CategoryId == categoryId && p.IsActive)
            .ToListAsync();

        _cache.Set(cacheKey, products, TimeSpan.FromMinutes(30));

        return products;
    }

    public async Task<PagedResult<Product>> GetProductsPagedAsync(int page, int pageSize)
    {
        // Efficient pagination
        var totalCount = await _context.Products.CountAsync(p => p.IsActive);

        var products = await _context.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Category)
            .ToListAsync();

        return new PagedResult<Product>
        {
            Items = products,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task BulkUpdateProductsAsync(IEnumerable<Product> products)
    {
        // Batch updates for better performance
        _context.Products.UpdateRange(products);
        await _context.SaveChangesAsync();
    }
}

public class PagedResult<T>
{
    public IEnumerable<T> Items { get; set; } = new List<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}
```

## Comparison with JPA/Hibernate

| EF Core          | JPA/Hibernate     | Purpose                  |
| ---------------- | ----------------- | ------------------------ |
| `DbContext`      | `EntityManager`   | Main ORM context         |
| `DbSet<T>`       | `Repository<T>`   | Entity collections       |
| `Include()`      | `@JoinFetch`      | Eager loading            |
| `AsNoTracking()` | Read-only queries | Performance optimization |
| Migrations       | Flyway/Liquibase  | Database versioning      |
| `[Table]`        | `@Entity`         | Entity mapping           |
| `[Column]`       | `@Column`         | Property mapping         |
| `[ForeignKey]`   | `@JoinColumn`     | Foreign key mapping      |

## Best Practices

### EF Core Best Practices

1. **Use AsNoTracking()** for read-only queries
2. **Implement repository pattern** for abstraction
3. **Use Unit of Work** for transaction management
4. **Optimize includes** and avoid N+1 queries
5. **Use migrations** for database changes
6. **Implement caching** for frequently accessed data
7. **Use connection pooling** in production
8. **Monitor query performance** with logging

### Database Design Best Practices

1. **Use appropriate indexes** for query performance
2. **Implement proper foreign key constraints**
3. **Use database-generated values** for IDs
4. **Implement soft deletes** when needed
5. **Use appropriate data types** for columns
6. **Design for scalability** from the beginning
7. **Implement audit trails** for tracking changes

This comprehensive guide covers Entity Framework Core fundamentals and advanced patterns for effective data access in .NET applications.

## Next Steps

Continue to [Authentication and Authorization](15-authentication-authorization.md) to learn about securing your .NET applications.
