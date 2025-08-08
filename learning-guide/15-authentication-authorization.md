# Authentication and Authorization

## Overview

Security is a critical aspect of any application. This guide covers authentication (verifying identity) and authorization (controlling access) in .NET applications, including modern patterns like JWT tokens, OAuth 2.0, and role-based access control.

## ASP.NET Core Identity

### Basic Identity Setup

```csharp
// Models/ApplicationUser.cs
public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public UserProfile? Profile { get; set; }
}

public class ApplicationRole : IdentityRole
{
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public class UserRole : IdentityUserRole<string>
{
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public string? AssignedBy { get; set; }

    // Navigation properties
    public ApplicationUser User { get; set; } = null!;
    public ApplicationRole Role { get; set; } = null!;
}

public class UserProfile
{
    public string UserId { get; set; } = string.Empty;
    public string? Avatar { get; set; }
    public string? Bio { get; set; }
    public string? Company { get; set; }
    public string? Website { get; set; }
    public DateTime? DateOfBirth { get; set; }

    // Navigation property
    public ApplicationUser User { get; set; } = null!;
}

public class Permission
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;

    // Navigation properties
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public class RolePermission
{
    public string RoleId { get; set; } = string.Empty;
    public int PermissionId { get; set; }
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    public string? GrantedBy { get; set; }

    // Navigation properties
    public ApplicationRole Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}

// Data/ApplicationDbContext.cs
public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<UserProfile> UserProfiles { get; set; }
    public DbSet<Permission> Permissions { get; set; }
    public DbSet<RolePermission> RolePermissions { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Rename Identity tables (optional)
        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<ApplicationRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");

        // Configure relationships
        builder.Entity<UserRole>(entity =>
        {
            entity.HasOne(ur => ur.User)
                  .WithMany(u => u.UserRoles)
                  .HasForeignKey(ur => ur.UserId);

            entity.HasOne(ur => ur.Role)
                  .WithMany(r => r.UserRoles)
                  .HasForeignKey(ur => ur.RoleId);
        });

        builder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(up => up.UserId);
            entity.HasOne(up => up.User)
                  .WithOne(u => u.Profile)
                  .HasForeignKey<UserProfile>(up => up.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(rp => new { rp.RoleId, rp.PermissionId });

            entity.HasOne(rp => rp.Role)
                  .WithMany(r => r.RolePermissions)
                  .HasForeignKey(rp => rp.RoleId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rp => rp.Permission)
                  .WithMany(p => p.RolePermissions)
                  .HasForeignKey(rp => rp.PermissionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Seed data
        SeedIdentityData(builder);
    }

    private void SeedIdentityData(ModelBuilder builder)
    {
        // Seed roles
        var adminRoleId = Guid.NewGuid().ToString();
        var userRoleId = Guid.NewGuid().ToString();
        var moderatorRoleId = Guid.NewGuid().ToString();

        builder.Entity<ApplicationRole>().HasData(
            new ApplicationRole
            {
                Id = adminRoleId,
                Name = "Administrator",
                NormalizedName = "ADMINISTRATOR",
                Description = "Full system access",
                ConcurrencyStamp = Guid.NewGuid().ToString()
            },
            new ApplicationRole
            {
                Id = userRoleId,
                Name = "User",
                NormalizedName = "USER",
                Description = "Standard user access",
                ConcurrencyStamp = Guid.NewGuid().ToString()
            },
            new ApplicationRole
            {
                Id = moderatorRoleId,
                Name = "Moderator",
                NormalizedName = "MODERATOR",
                Description = "Content moderation access",
                ConcurrencyStamp = Guid.NewGuid().ToString()
            }
        );

        // Seed permissions
        builder.Entity<Permission>().HasData(
            new Permission { Id = 1, Name = "users.create", Description = "Create users", Category = "User Management" },
            new Permission { Id = 2, Name = "users.read", Description = "View users", Category = "User Management" },
            new Permission { Id = 3, Name = "users.update", Description = "Update users", Category = "User Management" },
            new Permission { Id = 4, Name = "users.delete", Description = "Delete users", Category = "User Management" },
            new Permission { Id = 5, Name = "products.create", Description = "Create products", Category = "Product Management" },
            new Permission { Id = 6, Name = "products.read", Description = "View products", Category = "Product Management" },
            new Permission { Id = 7, Name = "products.update", Description = "Update products", Category = "Product Management" },
            new Permission { Id = 8, Name = "products.delete", Description = "Delete products", Category = "Product Management" },
            new Permission { Id = 9, Name = "reports.view", Description = "View reports", Category = "Reporting" },
            new Permission { Id = 10, Name = "system.admin", Description = "System administration", Category = "System" }
        );

        // Seed role permissions
        builder.Entity<RolePermission>().HasData(
            // Administrator permissions (all)
            new RolePermission { RoleId = adminRoleId, PermissionId = 1 },
            new RolePermission { RoleId = adminRoleId, PermissionId = 2 },
            new RolePermission { RoleId = adminRoleId, PermissionId = 3 },
            new RolePermission { RoleId = adminRoleId, PermissionId = 4 },
            new RolePermission { RoleId = adminRoleId, PermissionId = 5 },
            new RolePermission { RoleId = adminRoleId, PermissionId = 6 },
            new RolePermission { RoleId = adminRoleId, PermissionId = 7 },
            new RolePermission { RoleId = adminRoleId, PermissionId = 8 },
            new RolePermission { RoleId = adminRoleId, PermissionId = 9 },
            new RolePermission { RoleId = adminRoleId, PermissionId = 10 },

            // User permissions (read only)
            new RolePermission { RoleId = userRoleId, PermissionId = 2 },
            new RolePermission { RoleId = userRoleId, PermissionId = 6 },

            // Moderator permissions
            new RolePermission { RoleId = moderatorRoleId, PermissionId = 2 },
            new RolePermission { RoleId = moderatorRoleId, PermissionId = 3 },
            new RolePermission { RoleId = moderatorRoleId, PermissionId = 6 },
            new RolePermission { RoleId = moderatorRoleId, PermissionId = 7 },
            new RolePermission { RoleId = moderatorRoleId, PermissionId = 9 }
        );
    }
}

// Program.cs - Identity Configuration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequiredUniqueChars = 6;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(30);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.RequireUniqueEmail = true;
    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

    // Sign-in settings
    options.SignIn.RequireConfirmedEmail = true;
    options.SignIn.RequireConfirmedPhoneNumber = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Configure cookie authentication
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(24);
    options.SlidingExpiration = true;
    options.Cookie.Name = "YourAppAuth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});
```

### Identity Services

```csharp
// Services/IUserService.cs
public interface IUserService
{
    Task<ApplicationUser?> GetUserByIdAsync(string userId);
    Task<ApplicationUser?> GetUserByEmailAsync(string email);
    Task<IEnumerable<ApplicationUser>> GetAllUsersAsync();
    Task<IdentityResult> CreateUserAsync(CreateUserDto createUserDto, string password);
    Task<IdentityResult> UpdateUserAsync(string userId, UpdateUserDto updateUserDto);
    Task<IdentityResult> DeleteUserAsync(string userId);
    Task<IdentityResult> AddToRoleAsync(string userId, string roleName);
    Task<IdentityResult> RemoveFromRoleAsync(string userId, string roleName);
    Task<IList<string>> GetUserRolesAsync(string userId);
    Task<bool> CheckPasswordAsync(ApplicationUser user, string password);
    Task<IdentityResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
    Task<string> GenerateEmailConfirmationTokenAsync(ApplicationUser user);
    Task<IdentityResult> ConfirmEmailAsync(ApplicationUser user, string token);
}

// Services/UserService.cs
public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ILogger<UserService> _logger;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ILogger<UserService> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
    }

    public async Task<ApplicationUser?> GetUserByIdAsync(string userId)
    {
        return await _userManager.FindByIdAsync(userId);
    }

    public async Task<ApplicationUser?> GetUserByEmailAsync(string email)
    {
        return await _userManager.FindByEmailAsync(email);
    }

    public async Task<IEnumerable<ApplicationUser>> GetAllUsersAsync()
    {
        return _userManager.Users.Where(u => u.IsActive).ToList();
    }

    public async Task<IdentityResult> CreateUserAsync(CreateUserDto createUserDto, string password)
    {
        var user = new ApplicationUser
        {
            UserName = createUserDto.Email,
            Email = createUserDto.Email,
            FirstName = createUserDto.FirstName,
            LastName = createUserDto.LastName,
            EmailConfirmed = false,
            IsActive = true
        };

        var result = await _userManager.CreateAsync(user, password);

        if (result.Succeeded)
        {
            // Add default role
            await _userManager.AddToRoleAsync(user, "User");

            _logger.LogInformation("User created: {Email}", user.Email);
        }
        else
        {
            _logger.LogError("Failed to create user {Email}: {Errors}",
                createUserDto.Email, string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        return result;
    }

    public async Task<IdentityResult> UpdateUserAsync(string userId, UpdateUserDto updateUserDto)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed(new IdentityError { Description = "User not found" });
        }

        user.FirstName = updateUserDto.FirstName ?? user.FirstName;
        user.LastName = updateUserDto.LastName ?? user.LastName;
        user.PhoneNumber = updateUserDto.PhoneNumber ?? user.PhoneNumber;

        return await _userManager.UpdateAsync(user);
    }

    public async Task<IdentityResult> DeleteUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed(new IdentityError { Description = "User not found" });
        }

        // Soft delete
        user.IsActive = false;
        return await _userManager.UpdateAsync(user);
    }

    public async Task<IdentityResult> AddToRoleAsync(string userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed(new IdentityError { Description = "User not found" });
        }

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            return IdentityResult.Failed(new IdentityError { Description = "Role not found" });
        }

        return await _userManager.AddToRoleAsync(user, roleName);
    }

    public async Task<IdentityResult> RemoveFromRoleAsync(string userId, string roleName)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed(new IdentityError { Description = "User not found" });
        }

        return await _userManager.RemoveFromRoleAsync(user, roleName);
    }

    public async Task<IList<string>> GetUserRolesAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return new List<string>();
        }

        return await _userManager.GetRolesAsync(user);
    }

    public async Task<bool> CheckPasswordAsync(ApplicationUser user, string password)
    {
        return await _userManager.CheckPasswordAsync(user, password);
    }

    public async Task<IdentityResult> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed(new IdentityError { Description = "User not found" });
        }

        return await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
    }

    public async Task<string> GenerateEmailConfirmationTokenAsync(ApplicationUser user)
    {
        return await _userManager.GenerateEmailConfirmationTokenAsync(user);
    }

    public async Task<IdentityResult> ConfirmEmailAsync(ApplicationUser user, string token)
    {
        return await _userManager.ConfirmEmailAsync(user, token);
    }
}

// DTOs
public class CreateUserDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Phone]
    public string? PhoneNumber { get; set; }
}

public class UpdateUserDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    [Phone]
    public string? PhoneNumber { get; set; }
}
```

## JWT Authentication

### JWT Configuration and Services

```csharp
// Models/JwtModels.cs
public class JwtSettings
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationInMinutes { get; set; } = 60;
    public int RefreshTokenExpirationInDays { get; set; } = 7;
}

public class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime Expires { get; set; }
    public UserDto User { get; set; } = null!;
}

public class RefreshTokenRequest
{
    [Required]
    public string Token { get; set; } = string.Empty;

    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public class UserDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = new List<string>();
    public IList<string> Permissions { get; set; } = new List<string>();
}

// Services/IJwtService.cs
public interface IJwtService
{
    Task<LoginResponse> AuthenticateAsync(LoginRequest request);
    Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request);
    Task<bool> RevokeTokenAsync(string userId);
    Task<ClaimsPrincipal?> ValidateTokenAsync(string token);
    string GenerateAccessToken(ApplicationUser user, IList<string> roles, IList<string> permissions);
    string GenerateRefreshToken();
}

// Services/JwtService.cs
public class JwtService : IJwtService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<JwtService> _logger;
    private readonly JwtSettings _jwtSettings;

    public JwtService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IConfiguration configuration,
        ApplicationDbContext context,
        ILogger<JwtService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
        _context = context;
        _logger = logger;
        _jwtSettings = configuration.GetSection("JwtSettings").Get<JwtSettings>()!;
    }

    public async Task<LoginResponse> AuthenticateAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("Invalid credentials");
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            if (result.IsLockedOut)
            {
                throw new UnauthorizedAccessException("Account locked due to multiple failed attempts");
            }

            throw new UnauthorizedAccessException("Invalid credentials");
        }

        if (!user.EmailConfirmed)
        {
            throw new UnauthorizedAccessException("Email not confirmed");
        }

        // Get user roles and permissions
        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await GetUserPermissionsAsync(user.Id);

        var token = GenerateAccessToken(user, roles, permissions);
        var refreshToken = GenerateRefreshToken();

        // Store refresh token
        await StoreRefreshTokenAsync(user.Id, refreshToken, request.RememberMe);

        // Update last login
        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        _logger.LogInformation("User authenticated: {Email}", user.Email);

        return new LoginResponse
        {
            Token = token,
            RefreshToken = refreshToken,
            Expires = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes),
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Roles = roles,
                Permissions = permissions
            }
        };
    }

    public async Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var principal = ValidateTokenWithoutExpiry(request.Token);
        if (principal == null)
        {
            throw new UnauthorizedAccessException("Invalid token");
        }

        var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException("Invalid token");
        }

        var storedRefreshToken = await GetStoredRefreshTokenAsync(userId);
        if (storedRefreshToken != request.RefreshToken)
        {
            throw new UnauthorizedAccessException("Invalid refresh token");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("User not found");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await GetUserPermissionsAsync(user.Id);

        var newToken = GenerateAccessToken(user, roles, permissions);
        var newRefreshToken = GenerateRefreshToken();

        await StoreRefreshTokenAsync(user.Id, newRefreshToken, false);

        return new LoginResponse
        {
            Token = newToken,
            RefreshToken = newRefreshToken,
            Expires = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes),
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Roles = roles,
                Permissions = permissions
            }
        };
    }

    public async Task<bool> RevokeTokenAsync(string userId)
    {
        try
        {
            await RemoveRefreshTokenAsync(userId);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<ClaimsPrincipal?> ValidateTokenAsync(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_jwtSettings.SecretKey);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);
            return principal;
        }
        catch
        {
            return null;
        }
    }

    public string GenerateAccessToken(ApplicationUser user, IList<string> roles, IList<string> permissions)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName!),
            new(ClaimTypes.Email, user.Email!),
            new("FirstName", user.FirstName),
            new("LastName", user.LastName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        // Add role claims
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        // Add permission claims
        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var randomBytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    private ClaimsPrincipal? ValidateTokenWithoutExpiry(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_jwtSettings.SecretKey);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtSettings.Audience,
                ValidateLifetime = false, // Don't validate expiry for refresh
                ClockSkew = TimeSpan.Zero
            };

            var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);
            return principal;
        }
        catch
        {
            return null;
        }
    }

    private async Task<IList<string>> GetUserPermissionsAsync(string userId)
    {
        var permissions = await _context.Users
            .Where(u => u.Id == userId)
            .SelectMany(u => u.UserRoles)
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Name)
            .Distinct()
            .ToListAsync();

        return permissions;
    }

    private async Task StoreRefreshTokenAsync(string userId, string refreshToken, bool rememberMe)
    {
        var expiry = rememberMe
            ? DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationInDays)
            : DateTime.UtcNow.AddDays(1);

        // Store in database or cache - implementation depends on your choice
        // For simplicity, using UserTokens table
        await _userManager.SetAuthenticationTokenAsync(
            await _userManager.FindByIdAsync(userId),
            "RefreshToken",
            "RefreshToken",
            refreshToken);
    }

    private async Task<string?> GetStoredRefreshTokenAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return await _userManager.GetAuthenticationTokenAsync(user, "RefreshToken", "RefreshToken");
    }

    private async Task RemoveRefreshTokenAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        await _userManager.RemoveAuthenticationTokenAsync(user, "RefreshToken", "RefreshToken");
    }
}

// Program.cs - JWT Configuration
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()!;

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtSettings.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            if (context.Exception.GetType() == typeof(SecurityTokenExpiredException))
            {
                context.Response.Headers.Add("Token-Expired", "true");
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddScoped<IJwtService, JwtService>();
```

### Authentication Controller

```csharp
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IJwtService _jwtService;
    private readonly IUserService _userService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IJwtService jwtService, IUserService userService, ILogger<AuthController> logger)
    {
        _jwtService = jwtService;
        _userService = userService;
        _logger = logger;
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LoginResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var response = await _jwtService.AuthenticateAsync(request);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning("Failed login attempt for {Email}: {Message}", request.Email, ex.Message);
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login for {Email}", request.Email);
            return StatusCode(500, new { message = "An error occurred during login" });
        }
    }

    [HttpPost("refresh")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LoginResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var response = await _jwtService.RefreshTokenAsync(request);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during token refresh");
            return StatusCode(500, new { message = "An error occurred during token refresh" });
        }
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            await _jwtService.RevokeTokenAsync(userId);
        }

        return Ok(new { message = "Logged out successfully" });
    }

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var createUserDto = new CreateUserDto
            {
                Email = request.Email,
                FirstName = request.FirstName,
                LastName = request.LastName,
                PhoneNumber = request.PhoneNumber
            };

            var result = await _userService.CreateUserAsync(createUserDto, request.Password);

            if (result.Succeeded)
            {
                // Send email confirmation (implementation depends on your email service)
                // await _emailService.SendEmailConfirmationAsync(user);

                return CreatedAtAction(nameof(Login), new { message = "User created successfully. Please check your email to confirm your account." });
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return BadRequest(ModelState);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during user registration for {Email}", request.Email);
            return StatusCode(500, new { message = "An error occurred during registration" });
        }
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(UserDto))]
    public async Task<ActionResult<UserDto>> GetCurrentUser()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var user = await _userService.GetUserByIdAsync(userId);
        if (user == null)
        {
            return NotFound();
        }

        var roles = await _userService.GetUserRolesAsync(userId);

        return Ok(new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Roles = roles
        });
    }
}

public class RegisterRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Compare("Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [Phone]
    public string? PhoneNumber { get; set; }
}
```

## Authorization Patterns

### Role-Based Authorization

```csharp
// Custom Authorization Attributes
public class RequirePermissionAttribute : AuthorizeAttribute, IAuthorizationRequirement
{
    public string Permission { get; }

    public RequirePermissionAttribute(string permission)
    {
        Permission = permission;
        Policy = $"RequirePermission.{permission}";
    }
}

public class PermissionAuthorizationHandler : AuthorizationHandler<RequirePermissionAttribute>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RequirePermissionAttribute requirement)
    {
        var permissions = context.User.FindAll("permission").Select(c => c.Value);

        if (permissions.Contains(requirement.Permission))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

// Resource-based Authorization
public class ResourceAuthorizationRequirement : IAuthorizationRequirement
{
    public string Action { get; }

    public ResourceAuthorizationRequirement(string action)
    {
        Action = action;
    }
}

public class ProductAuthorizationHandler : AuthorizationHandler<ResourceAuthorizationRequirement, Product>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ResourceAuthorizationRequirement requirement,
        Product resource)
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        switch (requirement.Action)
        {
            case "Read":
                // Anyone can read active products
                if (resource.IsActive)
                {
                    context.Succeed(requirement);
                }
                // Admins can read any product
                else if (context.User.IsInRole("Administrator"))
                {
                    context.Succeed(requirement);
                }
                break;

            case "Edit":
                // Only admins and moderators can edit
                if (context.User.IsInRole("Administrator") || context.User.IsInRole("Moderator"))
                {
                    context.Succeed(requirement);
                }
                break;

            case "Delete":
                // Only admins can delete
                if (context.User.IsInRole("Administrator"))
                {
                    context.Succeed(requirement);
                }
                break;
        }

        return Task.CompletedTask;
    }
}

// Program.cs - Authorization Configuration
builder.Services.AddAuthorization(options =>
{
    // Role-based policies
    options.AddPolicy("RequireAdministrator", policy =>
        policy.RequireRole("Administrator"));

    options.AddPolicy("RequireModeratorOrAdmin", policy =>
        policy.RequireRole("Administrator", "Moderator"));

    // Permission-based policies
    options.AddPolicy("RequirePermission.users.create", policy =>
        policy.Requirements.Add(new RequirePermissionAttribute("users.create")));

    options.AddPolicy("RequirePermission.products.create", policy =>
        policy.Requirements.Add(new RequirePermissionAttribute("products.create")));

    // Custom policies
    options.AddPolicy("MinimumAge18", policy =>
        policy.Requirements.Add(new MinimumAgeRequirement(18)));
});

builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, ProductAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, MinimumAgeAuthorizationHandler>();

// Usage in Controllers
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IAuthorizationService _authorizationService;

    public ProductsController(IProductService productService, IAuthorizationService authorizationService)
    {
        _productService = productService;
        _authorizationService = authorizationService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
    {
        var products = await _productService.GetAllProductsAsync();

        // Filter based on user permissions
        var filteredProducts = new List<Product>();
        foreach (var product in products)
        {
            var authResult = await _authorizationService.AuthorizeAsync(User, product, "Read");
            if (authResult.Succeeded)
            {
                filteredProducts.Add(product);
            }
        }

        return Ok(filteredProducts);
    }

    [HttpPost]
    [RequirePermission("products.create")]
    public async Task<ActionResult<Product>> CreateProduct([FromBody] CreateProductDto dto)
    {
        var product = await _productService.CreateProductAsync(dto);
        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<Product>> UpdateProduct(int id, [FromBody] UpdateProductDto dto)
    {
        var product = await _productService.GetProductByIdAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        var authResult = await _authorizationService.AuthorizeAsync(User, product, "Edit");
        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var updatedProduct = await _productService.UpdateProductAsync(id, dto);
        return Ok(updatedProduct);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _productService.GetProductByIdAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        var authResult = await _authorizationService.AuthorizeAsync(User, product, "Delete");
        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        await _productService.DeleteProductAsync(id);
        return NoContent();
    }
}
```

## OAuth 2.0 and External Providers

### Google OAuth Configuration

```csharp
// Program.cs - Google OAuth
builder.Services.AddAuthentication()
    .AddJwtBearer() // Existing JWT configuration
    .AddGoogle(options =>
    {
        options.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
        options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
        options.CallbackPath = "/signin-google";

        // Request additional scopes
        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.Events.OnCreatingTicket = async context =>
        {
            // Get user info from Google
            var userInfo = context.Identity;
            var email = userInfo?.FindFirst(ClaimTypes.Email)?.Value;
            var name = userInfo?.FindFirst(ClaimTypes.Name)?.Value;

            // Create or update user in database
            var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(email!);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = name?.Split(' ').FirstOrDefault() ?? "",
                    LastName = name?.Split(' ').Skip(1).FirstOrDefault() ?? "",
                    EmailConfirmed = true
                };

                await userManager.CreateAsync(user);
                await userManager.AddToRoleAsync(user, "User");
            }
        };
    });

// External Authentication Controller
[ApiController]
[Route("api/[controller]")]
public class ExternalAuthController : ControllerBase
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;

    public ExternalAuthController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _jwtService = jwtService;
    }

    [HttpPost("google")]
    public async Task<ActionResult<LoginResponse>> GoogleAuth([FromBody] ExternalAuthDto dto)
    {
        // Verify Google token
        var googleUser = await VerifyGoogleTokenAsync(dto.Token);
        if (googleUser == null)
        {
            return BadRequest("Invalid Google token");
        }

        var user = await _userManager.FindByEmailAsync(googleUser.Email);

        if (user == null)
        {
            // Create new user
            user = new ApplicationUser
            {
                UserName = googleUser.Email,
                Email = googleUser.Email,
                FirstName = googleUser.GivenName,
                LastName = googleUser.FamilyName,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            await _userManager.AddToRoleAsync(user, "User");
        }

        // Generate JWT token
        var roles = await _userManager.GetRolesAsync(user);
        var permissions = new List<string>(); // Get from service

        var token = _jwtService.GenerateAccessToken(user, roles, permissions);
        var refreshToken = _jwtService.GenerateRefreshToken();

        return Ok(new LoginResponse
        {
            Token = token,
            RefreshToken = refreshToken,
            Expires = DateTime.UtcNow.AddMinutes(60),
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Roles = roles
            }
        });
    }

    private async Task<GoogleUserInfo?> VerifyGoogleTokenAsync(string token)
    {
        try
        {
            using var httpClient = new HttpClient();
            var response = await httpClient.GetAsync($"https://www.googleapis.com/oauth2/v1/tokeninfo?access_token={token}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<GoogleUserInfo>(json);
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}

public class ExternalAuthDto
{
    [Required]
    public string Token { get; set; } = string.Empty;

    public string Provider { get; set; } = "Google";
}

public class GoogleUserInfo
{
    public string Email { get; set; } = string.Empty;
    public string GivenName { get; set; } = string.Empty;
    public string FamilyName { get; set; } = string.Empty;
    public string Picture { get; set; } = string.Empty;
}
```

## Comparison with Spring Security

| .NET Security           | Spring Security           | Purpose                    |
| ----------------------- | ------------------------- | -------------------------- |
| `[Authorize]`           | `@PreAuthorize`           | Method-level authorization |
| `Identity`              | `UserDetailsService`      | User management            |
| `ClaimsPrincipal`       | `Authentication`          | Current user context       |
| `JWT Bearer`            | `JwtAuthenticationFilter` | JWT token handling         |
| `IAuthorizationHandler` | `AccessDecisionVoter`     | Custom authorization logic |
| `Policy`                | `@Secured`                | Role/permission checking   |

## Best Practices

### Security Best Practices

1. **Use HTTPS** everywhere in production
2. **Implement proper password policies**
3. **Use secure token storage** (HttpOnly cookies for web, secure storage for mobile)
4. **Implement token refresh** patterns
5. **Use principle of least privilege**
6. **Validate all inputs** and sanitize outputs
7. **Implement rate limiting** for authentication endpoints
8. **Log security events** for monitoring
9. **Use secure headers** (HSTS, CSP, etc.)
10. **Regular security audits** and dependency updates

### Authentication Best Practices

1. **Multi-factor authentication** for sensitive operations
2. **Account lockout** after failed attempts
3. **Email verification** for new accounts
4. **Password reset** with secure tokens
5. **Session management** with proper timeouts
6. **Audit trails** for authentication events

This comprehensive guide covers modern authentication and authorization patterns in .NET, providing the foundation for building secure applications.

## Next Steps

Continue to [Testing in .NET](16-testing-dotnet.md) to learn about unit testing, integration testing, and testing best practices.
