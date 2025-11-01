# Database Migration Helper Script
# Use this to quickly switch between local and Azure databases

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Warrancy Database Migration Helper" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

function Show-Menu {
    Write-Host "Select an option:" -ForegroundColor Yellow
    Write-Host "1. Apply migrations to LOCAL database (LocalDB)"
    Write-Host "2. Apply migrations to AZURE database"
    Write-Host "3. Create new migration"
    Write-Host "4. Rollback last migration"
    Write-Host "5. Check database status"
    Write-Host "6. Generate SQL script from migrations"
    Write-Host "7. Exit"
    Write-Host ""
}

function Apply-LocalMigrations {
    Write-Host "`nApplying migrations to LOCAL database..." -ForegroundColor Green
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    dotnet ef database update
    if ($LASTEXITCODE -eq 0) {
        Write-Host "? Local database updated successfully!" -ForegroundColor Green
    } else {
        Write-Host "? Failed to update local database" -ForegroundColor Red
    }
}

function Apply-AzureMigrations {
    Write-Host "`nApplying migrations to AZURE database..." -ForegroundColor Green
    Write-Host "??  Make sure you have the correct connection string!" -ForegroundColor Yellow
    Write-Host ""
    
    $azureConnectionString = Read-Host "Enter your Azure SQL connection string (or press Enter to use environment variable)"
    
    if ($azureConnectionString) {
        $env:ConnectionStrings__DefaultConnection = $azureConnectionString
    }
    
    if (-not $env:ConnectionStrings__DefaultConnection) {
        Write-Host "? No connection string provided!" -ForegroundColor Red
        return
    }
    
    Write-Host "Using connection string: $($env:ConnectionStrings__DefaultConnection.Substring(0, 50))..." -ForegroundColor Gray
    Write-Host ""
    
    $confirm = Read-Host "Are you sure you want to apply migrations to Azure? (yes/no)"
    if ($confirm -ne "yes") {
        Write-Host "? Cancelled" -ForegroundColor Yellow
        return
    }
    
    dotnet ef database update
    if ($LASTEXITCODE -eq 0) {
        Write-Host "? Azure database updated successfully!" -ForegroundColor Green
    } else {
        Write-Host "? Failed to update Azure database" -ForegroundColor Red
    }
}

function Create-NewMigration {
    Write-Host "`nCreating new migration..." -ForegroundColor Green
    $migrationName = Read-Host "Enter migration name (e.g., AddUserPhoneNumber)"
    
    if (-not $migrationName) {
        Write-Host "? Migration name is required!" -ForegroundColor Red
        return
    }
    
    dotnet ef migrations add $migrationName
    if ($LASTEXITCODE -eq 0) {
        Write-Host "? Migration created: $migrationName" -ForegroundColor Green
        Write-Host "Don't forget to apply it with option 1 or 2!" -ForegroundColor Yellow
    } else {
        Write-Host "? Failed to create migration" -ForegroundColor Red
    }
}

function Rollback-Migration {
    Write-Host "`nRolling back last migration..." -ForegroundColor Yellow
    
    # List migrations
    Write-Host "Current migrations:" -ForegroundColor Gray
    dotnet ef migrations list
    Write-Host ""
    
    $targetMigration = Read-Host "Enter migration name to rollback to (or '0' to remove all)"
    
    if ($targetMigration -eq "0") {
        $confirm = Read-Host "??  This will remove ALL migrations and data! Are you sure? (yes/no)"
        if ($confirm -ne "yes") {
            Write-Host "? Cancelled" -ForegroundColor Yellow
            return
        }
        dotnet ef database update 0
    } else {
        dotnet ef database update $targetMigration
    }
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "? Database rolled back successfully!" -ForegroundColor Green
    } else {
        Write-Host "? Failed to rollback" -ForegroundColor Red
    }
}

function Check-DatabaseStatus {
    Write-Host "`nChecking database status..." -ForegroundColor Green
    Write-Host ""
    Write-Host "=== Migrations List ===" -ForegroundColor Cyan
    dotnet ef migrations list
    Write-Host ""
    Write-Host "=== Pending Migrations ===" -ForegroundColor Cyan
    dotnet ef migrations has-pending-model-changes
    Write-Host ""
}

function Generate-SqlScript {
    Write-Host "`nGenerating SQL script from migrations..." -ForegroundColor Green
    $outputFile = "migration-script.sql"
    
    dotnet ef migrations script -o $outputFile
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "? SQL script generated: $outputFile" -ForegroundColor Green
        Write-Host "You can review and run this script manually in Azure Data Studio or SSMS" -ForegroundColor Yellow
    } else {
        Write-Host "? Failed to generate script" -ForegroundColor Red
    }
}

# Main loop
do {
    Show-Menu
    $choice = Read-Host "Enter your choice (1-7)"
    
    switch ($choice) {
        "1" { Apply-LocalMigrations }
        "2" { Apply-AzureMigrations }
        "3" { Create-NewMigration }
        "4" { Rollback-Migration }
        "5" { Check-DatabaseStatus }
        "6" { Generate-SqlScript }
        "7" { 
            Write-Host "`n?? Goodbye!" -ForegroundColor Cyan
            exit 
        }
        default { 
            Write-Host "`n? Invalid choice! Please select 1-7" -ForegroundColor Red 
        }
    }
    
    Write-Host "`n========================================`n" -ForegroundColor Cyan
    
} while ($true)
