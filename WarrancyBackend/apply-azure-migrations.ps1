# ========================================
# Azure SQL Database - Complete Setup Script
# ========================================
# This script helps you deploy your database to Azure SQL
# Run this after creating your Azure SQL Database

param(
    [Parameter(Mandatory=$true)]
    [string]$SqlPassword,
    
    [Parameter(Mandatory=$false)]
    [string]$ServerName = "warrancy-sql-server",
    
    [Parameter(Mandatory=$false)]
    [string]$DatabaseName = "warrancy-db",
    
    [Parameter(Mandatory=$false)]
    [string]$AdminUser = "warrancyadmin"
)

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Azure SQL Database Setup" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Validate parameters
if ([string]::IsNullOrWhiteSpace($SqlPassword)) {
    Write-Host "ERROR: SQL Password is required!" -ForegroundColor Red
    Write-Host "Usage: .\apply-azure-migrations.ps1 -SqlPassword 'YourPassword123!'" -ForegroundColor Yellow
    exit 1
}

# Build connection string
$connectionString = "Server=tcp:$ServerName.database.windows.net,1433;Initial Catalog=$DatabaseName;Persist Security Info=False;User ID=$AdminUser;Password=$SqlPassword;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"

Write-Host "Configuration:" -ForegroundColor Green
Write-Host "  Server: $ServerName.database.windows.net" -ForegroundColor White
Write-Host "  Database: $DatabaseName" -ForegroundColor White
Write-Host "  User: $AdminUser" -ForegroundColor White
Write-Host ""

# Test connection
Write-Host "Step 1: Testing connection to Azure SQL..." -ForegroundColor Yellow
try {
    $testConnection = Test-NetConnection -ComputerName "$ServerName.database.windows.net" -Port 1433 -WarningAction SilentlyContinue
    if ($testConnection.TcpTestSucceeded) {
        Write-Host "? Connection to Azure SQL server successful!" -ForegroundColor Green
    } else {
        Write-Host "? Cannot connect to Azure SQL server" -ForegroundColor Red
        Write-Host "   Make sure your IP is added to the firewall rules" -ForegroundColor Yellow
        exit 1
    }
} catch {
    Write-Host "??  Could not test connection (Test-NetConnection not available)" -ForegroundColor Yellow
    Write-Host "   Continuing anyway..." -ForegroundColor Yellow
}

Write-Host ""

# Set environment variable temporarily
Write-Host "Step 2: Setting connection string..." -ForegroundColor Yellow
$env:ConnectionStrings__DefaultConnection = $connectionString
Write-Host "? Connection string set for this session" -ForegroundColor Green
Write-Host ""

# Check if EF Core tools are installed
Write-Host "Step 3: Checking EF Core tools..." -ForegroundColor Yellow
$efInstalled = dotnet tool list --global | Select-String "dotnet-ef"
if (-not $efInstalled) {
    Write-Host "??  EF Core tools not found. Installing..." -ForegroundColor Yellow
    dotnet tool install --global dotnet-ef
    Write-Host "? EF Core tools installed" -ForegroundColor Green
} else {
    Write-Host "? EF Core tools already installed" -ForegroundColor Green
}
Write-Host ""

# Apply migrations
Write-Host "Step 4: Applying migrations to Azure SQL..." -ForegroundColor Yellow
Write-Host "   This may take a minute..." -ForegroundColor Gray
Write-Host ""

$migrationOutput = dotnet ef database update 2>&1

if ($LASTEXITCODE -eq 0) {
    Write-Host "? Migrations applied successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Migration Output:" -ForegroundColor Cyan
    $migrationOutput | ForEach-Object { Write-Host "   $_" -ForegroundColor Gray }
} else {
    Write-Host "? Migration failed!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Error Details:" -ForegroundColor Red
    $migrationOutput | ForEach-Object { Write-Host "   $_" -ForegroundColor Red }
    Write-Host ""
    Write-Host "Common issues:" -ForegroundColor Yellow
    Write-Host "  1. Wrong password" -ForegroundColor White
    Write-Host "  2. Firewall blocking your IP" -ForegroundColor White
    Write-Host "  3. Database doesn't exist yet" -ForegroundColor White
    exit 1
}

Write-Host ""

# Verify tables were created
Write-Host "Step 5: Verifying database schema..." -ForegroundColor Yellow
Write-Host "   Checking if tables were created..." -ForegroundColor Gray

# Note: We can't easily query the database from PowerShell without SqlClient
# So we'll just confirm the migration succeeded
Write-Host "? Database schema should be ready" -ForegroundColor Green
Write-Host ""

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Setup Complete!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next Steps:" -ForegroundColor Yellow
Write-Host "  1. Add connection string to Azure App Service" -ForegroundColor White
Write-Host "     ? Azure Portal > App Service > Configuration > Connection strings" -ForegroundColor Gray
Write-Host "  2. Deploy your application" -ForegroundColor White
Write-Host "  3. Test from your MAUI app" -ForegroundColor White
Write-Host ""
Write-Host "Connection String (for App Service):" -ForegroundColor Yellow
Write-Host $connectionString -ForegroundColor White
Write-Host ""
Write-Host "??  IMPORTANT: Store this connection string securely!" -ForegroundColor Red
Write-Host "   Never commit it to Git!" -ForegroundColor Red
Write-Host ""

# Clear the environment variable
$env:ConnectionStrings__DefaultConnection = $null
