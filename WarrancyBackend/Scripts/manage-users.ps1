#!/usr/bin/env pwsh
<#
.SYNOPSIS
    User Management Script for WarrancyBackend LocalDB
    
.DESCRIPTION
    A comprehensive script to view, delete, and manage users in the local WarrancyDb database.
    Supports multiple operations with interactive menus and detailed output.
    
.PARAMETER Action
    The action to perform: list, delete, delete-all-google, stats, search, or interactive
    
.PARAMETER UserId
    The GUID of the user to delete (required for 'delete' action)
    
.PARAMETER SearchTerm
    Search term for email or name (required for 'search' action)
    
.EXAMPLE
    .\manage-users.ps1
    # Interactive mode with menu
    
.EXAMPLE
    .\manage-users.ps1 -Action list
    # List all users
    
.EXAMPLE
    .\manage-users.ps1 -Action delete -UserId "085a6276-ab5e-49a8-b326-71a4ffd1d311"
    # Delete a specific user
    
.EXAMPLE
    .\manage-users.ps1 -Action delete-all-google
    # Delete all users with Google provider
    
.EXAMPLE
    .\manage-users.ps1 -Action search -SearchTerm "gmail.com"
    # Search for users with gmail.com in their email
    
.EXAMPLE
    .\manage-users.ps1 -Action stats
    # Show database statistics
#>

param(
    [Parameter(Mandatory=$false)]
    [ValidateSet("list", "delete", "delete-all-google", "stats", "search", "interactive")]
    [string]$Action = "interactive",
    
    [Parameter(Mandatory=$false)]
    [string]$UserId,
    
    [Parameter(Mandatory=$false)]
    [string]$SearchTerm
)

# Connection string for LocalDB
$connectionString = "Server=(localdb)\mssqllocaldb;Database=WarrancyDb;Trusted_Connection=True;MultipleActiveResultSets=true"

# Load SQL Server assembly
Add-Type -AssemblyName "System.Data"

function Get-DbConnection {
    try {
        $connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
        $connection.Open()
        return $connection
    }
    catch {
        Write-Host ""
        Write-Host "? Error: Could not connect to database" -ForegroundColor Red
        Write-Host "   Message: $($_.Exception.Message)" -ForegroundColor Red
        Write-Host ""
        Write-Host "?? Make sure LocalDB is running. Try:" -ForegroundColor Yellow
        Write-Host "   sqllocaldb start mssqllocaldb" -ForegroundColor White
        exit 1
    }
}

function Show-Header {
    param([string]$Title)
    Write-Host ""
    Write-Host "???????????????????????????????????????????????????????" -ForegroundColor Cyan
    Write-Host "  $Title" -ForegroundColor Cyan
    Write-Host "???????????????????????????????????????????????????????" -ForegroundColor Cyan
    Write-Host ""
}

function List-AllUsers {
    Show-Header "?? All Users in Database"
    
    $connection = Get-DbConnection
    
    try {
        $query = @"
SELECT 
    Id,
    Email,
    Name,
    ExternalProvider,
    ExternalProviderId,
    CreatedAt,
    UpdatedAt,
    (SELECT COUNT(*) FROM Documents WHERE OwnerId = Users.Id) as DocumentCount
FROM Users
ORDER BY CreatedAt DESC
"@
        
        $command = New-Object System.Data.SqlClient.SqlCommand($query, $connection)
        $reader = $command.ExecuteReader()
        
        $userCount = 0
        while ($reader.Read()) {
            $userCount++
            
            $provider = if ($reader["ExternalProvider"] -eq [DBNull]::Value) { "Local" } else { $reader["ExternalProvider"] }
            $providerColor = if ($provider -eq "google.com") { "Yellow" } elseif ($provider -eq "Local") { "Green" } else { "White" }
            
            Write-Host "??????????????????????????????????????????????????????????" -ForegroundColor DarkGray
            Write-Host "? User #$userCount" -ForegroundColor White
            Write-Host "??????????????????????????????????????????????????????????" -ForegroundColor DarkGray
            Write-Host "? ?? ID:        " -NoNewline -ForegroundColor DarkGray
            Write-Host "$($reader["Id"])" -ForegroundColor White
            Write-Host "? ?? Email:     " -NoNewline -ForegroundColor DarkGray
            Write-Host "$($reader["Email"])" -ForegroundColor Cyan
            Write-Host "? ?? Name:      " -NoNewline -ForegroundColor DarkGray
            Write-Host "$($reader["Name"])" -ForegroundColor White
            Write-Host "? ?? Provider:  " -NoNewline -ForegroundColor DarkGray
            Write-Host "$provider" -ForegroundColor $providerColor
            Write-Host "? ?? Created:   " -NoNewline -ForegroundColor DarkGray
            Write-Host "$($reader["CreatedAt"])" -ForegroundColor Gray
            Write-Host "? ?? Documents: " -NoNewline -ForegroundColor DarkGray
            Write-Host "$($reader["DocumentCount"])" -ForegroundColor Magenta
            Write-Host "??????????????????????????????????????????????????????????" -ForegroundColor DarkGray
            Write-Host ""
        }
        
        $reader.Close()
        
        if ($userCount -eq 0) {
            Write-Host "  No users found in database" -ForegroundColor Yellow
            Write-Host ""
        }
        else {
            Write-Host "???????????????????????????????????????????????????????" -ForegroundColor Cyan
            Write-Host "  Total Users: $userCount" -ForegroundColor Green
            Write-Host "???????????????????????????????????????????????????????" -ForegroundColor Cyan
        }
    }
    finally {
        $connection.Close()
    }
}

function Show-Statistics {
    Show-Header "?? Database Statistics"
    
    $connection = Get-DbConnection
    
    try {
        # Get user statistics
        $statsQuery = @"
SELECT 
    COUNT(*) as TotalUsers,
    COUNT(CASE WHEN ExternalProvider = 'google.com' THEN 1 END) as GoogleUsers,
    COUNT(CASE WHEN ExternalProvider IS NULL THEN 1 END) as LocalUsers,
    COUNT(CASE WHEN ExternalProvider NOT IN ('google.com') AND ExternalProvider IS NOT NULL THEN 1 END) as OtherProviders
FROM Users
"@
        
        $command = New-Object System.Data.SqlClient.SqlCommand($statsQuery, $connection)
        $reader = $command.ExecuteReader()
        
        if ($reader.Read()) {
            Write-Host "?? User Statistics:" -ForegroundColor Cyan
            Write-Host "   Total Users:      " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["TotalUsers"])" -ForegroundColor Green
            Write-Host "   Local Users:      " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["LocalUsers"])" -ForegroundColor Green
            Write-Host "   Google Users:     " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["GoogleUsers"])" -ForegroundColor Yellow
            Write-Host "   Other Providers:  " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["OtherProviders"])" -ForegroundColor White
        }
        $reader.Close()
        
        Write-Host ""
        
        # Get document statistics
        $docStatsQuery = @"
SELECT 
    COUNT(*) as TotalDocuments,
    COUNT(CASE WHEN CAST(Documents AS nvarchar(max)) LIKE '%Warranty%' THEN 1 END) as Warranties,
    COUNT(CASE WHEN CAST(Documents AS nvarchar(max)) LIKE '%Contract%' THEN 1 END) as Contracts,
    COUNT(CASE WHEN CAST(Documents AS nvarchar(max)) LIKE '%Invoice%' THEN 1 END) as Invoices,
    COUNT(CASE WHEN CAST(Documents AS nvarchar(max)) LIKE '%Certificate%' THEN 1 END) as Certificates
FROM Documents
"@
        
        $command = New-Object System.Data.SqlClient.SqlCommand($docStatsQuery, $connection)
        $reader = $command.ExecuteReader()
        
        if ($reader.Read()) {
            Write-Host "?? Document Statistics:" -ForegroundColor Cyan
            Write-Host "   Total Documents:  " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["TotalDocuments"])" -ForegroundColor Green
            Write-Host "   Warranties:       " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["Warranties"])" -ForegroundColor Magenta
            Write-Host "   Contracts:        " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["Contracts"])" -ForegroundColor Magenta
            Write-Host "   Invoices:         " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["Invoices"])" -ForegroundColor Magenta
            Write-Host "   Certificates:     " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["Certificates"])" -ForegroundColor Magenta
        }
        $reader.Close()
        
        Write-Host ""
        
        # Get recent activity
        $recentQuery = @"
SELECT TOP 5
    Name,
    Email,
    CreatedAt
FROM Users
ORDER BY CreatedAt DESC
"@
        
        $command = New-Object System.Data.SqlClient.SqlCommand($recentQuery, $connection)
        $reader = $command.ExecuteReader()
        
        Write-Host "?? Recent Users (Last 5):" -ForegroundColor Cyan
        $count = 0
        while ($reader.Read()) {
            $count++
            Write-Host "   $count. " -NoNewline -ForegroundColor Gray
            Write-Host "$($reader["Name"])" -NoNewline -ForegroundColor White
            Write-Host " ($($reader["Email"]))" -NoNewline -ForegroundColor DarkGray
            Write-Host " - $($reader["CreatedAt"])" -ForegroundColor Gray
        }
        $reader.Close()
        
        if ($count -eq 0) {
            Write-Host "   No users found" -ForegroundColor Yellow
        }
    }
    finally {
        $connection.Close()
    }
    
    Write-Host ""
}

function Search-Users {
    param([string]$SearchTerm)
    
    Show-Header "?? Search Results for: '$SearchTerm'"
    
    $connection = Get-DbConnection
    
    try {
        $query = @"
SELECT 
    Id,
    Email,
    Name,
    ExternalProvider,
    CreatedAt,
    (SELECT COUNT(*) FROM Documents WHERE OwnerId = Users.Id) as DocumentCount
FROM Users
WHERE 
    Email LIKE @SearchTerm OR
    Name LIKE @SearchTerm OR
    CAST(Id AS nvarchar(50)) LIKE @SearchTerm
ORDER BY CreatedAt DESC
"@
        
        $command = New-Object System.Data.SqlClient.SqlCommand($query, $connection)
        $command.Parameters.AddWithValue("@SearchTerm", "%$SearchTerm%") | Out-Null
        $reader = $command.ExecuteReader()
        
        $found = 0
        while ($reader.Read()) {
            $found++
            
            $provider = if ($reader["ExternalProvider"] -eq [DBNull]::Value) { "Local" } else { $reader["ExternalProvider"] }
            
            Write-Host "[$found] " -NoNewline -ForegroundColor Green
            Write-Host "$($reader["Name"])" -NoNewline -ForegroundColor White
            Write-Host " <$($reader["Email"])>" -ForegroundColor Cyan
            Write-Host "    ID: $($reader["Id"])" -ForegroundColor Gray
            Write-Host "    Provider: $provider | Documents: $($reader["DocumentCount"]) | Created: $($reader["CreatedAt"])" -ForegroundColor DarkGray
            Write-Host ""
        }
        
        $reader.Close()
        
        if ($found -eq 0) {
            Write-Host "  No users found matching '$SearchTerm'" -ForegroundColor Yellow
            Write-Host ""
        }
        else {
            Write-Host "  Found $found user(s)" -ForegroundColor Green
            Write-Host ""
        }
    }
    finally {
        $connection.Close()
    }
}

function Delete-User {
    param([string]$UserId)
    
    Show-Header "???  Delete User"
    
    if ([string]::IsNullOrWhiteSpace($UserId)) {
        Write-Host "? Error: User ID is required" -ForegroundColor Red
        Write-Host ""
        return
    }
    
    if (-not ($UserId -match '^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$')) {
        Write-Host "? Error: Invalid GUID format" -ForegroundColor Red
        Write-Host ""
        return
    }
    
    $connection = Get-DbConnection
    
    try {
        # First, get user details
        $query = "SELECT Id, Email, Name, ExternalProvider, (SELECT COUNT(*) FROM Documents WHERE OwnerId = Users.Id) as DocumentCount FROM Users WHERE Id = @UserId"
        $command = New-Object System.Data.SqlClient.SqlCommand($query, $connection)
        $command.Parameters.AddWithValue("@UserId", $UserId) | Out-Null
        $reader = $command.ExecuteReader()
        
        if ($reader.Read()) {
            $email = $reader["Email"]
            $name = $reader["Name"]
            $provider = if ($reader["ExternalProvider"] -eq [DBNull]::Value) { "Local" } else { $reader["ExternalProvider"] }
            $docCount = $reader["DocumentCount"]
            
            $reader.Close()
            
            Write-Host "??  You are about to delete:" -ForegroundColor Yellow
            Write-Host ""
            Write-Host "   Name:      $name" -ForegroundColor White
            Write-Host "   Email:     $email" -ForegroundColor Cyan
            Write-Host "   Provider:  $provider" -ForegroundColor Gray
            Write-Host "   Documents: $docCount" -ForegroundColor Magenta
            Write-Host ""
            
            if ($docCount -gt 0) {
                Write-Host "   ??  WARNING: This will also delete $docCount document(s)!" -ForegroundColor Red
                Write-Host ""
            }
            
            $confirmation = Read-Host "Type 'DELETE' to confirm"
            
            if ($confirmation -eq "DELETE") {
                Write-Host ""
                Write-Host "???  Deleting user..." -ForegroundColor Yellow
                
                # Delete user (cascade will delete documents)
                $deleteQuery = "DELETE FROM Users WHERE Id = @UserId"
                $deleteCommand = New-Object System.Data.SqlClient.SqlCommand($deleteQuery, $connection)
                $deleteCommand.Parameters.AddWithValue("@UserId", $UserId) | Out-Null
                $rowsAffected = $deleteCommand.ExecuteNonQuery()
                
                if ($rowsAffected -gt 0) {
                    Write-Host "? User deleted successfully!" -ForegroundColor Green
                    Write-Host ""
                }
                else {
                    Write-Host "??  No rows affected. User might have been already deleted." -ForegroundColor Yellow
                    Write-Host ""
                }
            }
            else {
                Write-Host ""
                Write-Host "? Operation cancelled" -ForegroundColor Red
                Write-Host ""
            }
        }
        else {
            $reader.Close()
            Write-Host "? User with ID $UserId not found" -ForegroundColor Red
            Write-Host ""
        }
    }
    finally {
        $connection.Close()
    }
}

function Delete-AllGoogleUsers {
    Show-Header "???  Delete All Google Users"
    
    $connection = Get-DbConnection
    
    try {
        # Get count of Google users
        $countQuery = "SELECT COUNT(*) as GoogleUserCount FROM Users WHERE ExternalProvider = 'google.com'"
        $command = New-Object System.Data.SqlClient.SqlCommand($countQuery, $connection)
        $count = [int]$command.ExecuteScalar()
        
        if ($count -eq 0) {
            Write-Host "??  No Google users found in the database" -ForegroundColor Yellow
            Write-Host ""
            return
        }
        
        # Show Google users
        Write-Host "Found $count Google user(s):" -ForegroundColor Yellow
        Write-Host ""
        
        $listQuery = "SELECT Id, Email, Name FROM Users WHERE ExternalProvider = 'google.com'"
        $command = New-Object System.Data.SqlClient.SqlCommand($listQuery, $connection)
        $reader = $command.ExecuteReader()
        
        while ($reader.Read()) {
            Write-Host "   • $($reader["Name"])" -NoNewline -ForegroundColor White
            Write-Host " <$($reader["Email"])>" -ForegroundColor Cyan
        }
        $reader.Close()
        
        Write-Host ""
        Write-Host "??  WARNING: This will delete all Google users and their documents!" -ForegroundColor Red
        Write-Host ""
        
        $confirmation = Read-Host "Type 'DELETE ALL' to confirm"
        
        if ($confirmation -eq "DELETE ALL") {
            Write-Host ""
            Write-Host "???  Deleting all Google users..." -ForegroundColor Yellow
            
            $deleteQuery = "DELETE FROM Users WHERE ExternalProvider = 'google.com'"
            $deleteCommand = New-Object System.Data.SqlClient.SqlCommand($deleteQuery, $connection)
            $rowsAffected = $deleteCommand.ExecuteNonQuery()
            
            Write-Host "? Deleted $rowsAffected Google user(s) successfully!" -ForegroundColor Green
            Write-Host ""
        }
        else {
            Write-Host ""
            Write-Host "? Operation cancelled" -ForegroundColor Red
            Write-Host ""
        }
    }
    finally {
        $connection.Close()
    }
}

function Show-InteractiveMenu {
    while ($true) {
        Clear-Host
        Write-Host ""
        Write-Host "?????????????????????????????????????????????????????????" -ForegroundColor Cyan
        Write-Host "?                                                       ?" -ForegroundColor Cyan
        Write-Host "?          WarrancyBackend User Management             ?" -ForegroundColor Cyan
        Write-Host "?                  LocalDB Edition                      ?" -ForegroundColor Cyan
        Write-Host "?                                                       ?" -ForegroundColor Cyan
        Write-Host "?????????????????????????????????????????????????????????" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "  1. ?? List All Users" -ForegroundColor White
        Write-Host "  2. ?? Search Users" -ForegroundColor White
        Write-Host "  3. ?? Show Statistics" -ForegroundColor White
        Write-Host "  4. ???  Delete User" -ForegroundColor White
        Write-Host "  5. ???  Delete All Google Users" -ForegroundColor Yellow
        Write-Host "  6. ?? Exit" -ForegroundColor Gray
        Write-Host ""
        Write-Host "???????????????????????????????????????????????????????" -ForegroundColor Cyan
        Write-Host ""
        
        $choice = Read-Host "Select an option (1-6)"
        
        switch ($choice) {
            "1" {
                Clear-Host
                List-AllUsers
                Read-Host "Press Enter to continue"
            }
            "2" {
                Clear-Host
                $searchTerm = Read-Host "Enter search term (email, name, or ID)"
                Search-Users -SearchTerm $searchTerm
                Read-Host "Press Enter to continue"
            }
            "3" {
                Clear-Host
                Show-Statistics
                Read-Host "Press Enter to continue"
            }
            "4" {
                Clear-Host
                $userId = Read-Host "Enter User ID (GUID)"
                Delete-User -UserId $userId
                Read-Host "Press Enter to continue"
            }
            "5" {
                Clear-Host
                Delete-AllGoogleUsers
                Read-Host "Press Enter to continue"
            }
            "6" {
                Clear-Host
                Write-Host ""
                Write-Host "?? Goodbye!" -ForegroundColor Green
                Write-Host ""
                exit 0
            }
            default {
                Write-Host ""
                Write-Host "? Invalid option. Please select 1-6" -ForegroundColor Red
                Start-Sleep -Seconds 1
            }
        }
    }
}

# Main execution
try {
    switch ($Action) {
        "list" {
            List-AllUsers
        }
        "delete" {
            if ([string]::IsNullOrWhiteSpace($UserId)) {
                Write-Host ""
                Write-Host "? Error: -UserId parameter is required for delete action" -ForegroundColor Red
                Write-Host ""
                Write-Host "Example: .\manage-users.ps1 -Action delete -UserId '085a6276-ab5e-49a8-b326-71a4ffd1d311'" -ForegroundColor Yellow
                Write-Host ""
                exit 1
            }
            Delete-User -UserId $UserId
        }
        "delete-all-google" {
            Delete-AllGoogleUsers
        }
        "stats" {
            Show-Statistics
        }
        "search" {
            if ([string]::IsNullOrWhiteSpace($SearchTerm)) {
                Write-Host ""
                Write-Host "? Error: -SearchTerm parameter is required for search action" -ForegroundColor Red
                Write-Host ""
                Write-Host "Example: .\manage-users.ps1 -Action search -SearchTerm 'gmail.com'" -ForegroundColor Yellow
                Write-Host ""
                exit 1
            }
            Search-Users -SearchTerm $SearchTerm
        }
        "interactive" {
            Show-InteractiveMenu
        }
    }
}
catch {
    Write-Host ""
    Write-Host "? An error occurred: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    exit 1
}
