# ??? Azure SQL Database Setup & Deployment Guide

## ? What We've Completed

### 1. **Local Development Setup** ?
- ? Installed Entity Framework Core packages
- ? Created `WarrancyDbContext` with all entities configured
- ? Updated repositories to use EF Core instead of in-memory storage
- ? Created initial database migration
- ? Applied migration to LocalDB (local database created)
- ? Configured connection strings for local development
- ? Created `apply-azure-migrations.ps1` script for easy deployment
- ? Updated `.gitignore` to protect sensitive configuration

### 2. **Database Schema Created** ?
Your database now includes:
- **Users table** - with authentication fields (Email, Name, External Provider info)
- **Documents table** - using Table-Per-Hierarchy (TPH) for polymorphism
  - Warranties
  - Contracts
  - Invoices
  - Certificates
  - Receipts
  - Templated Documents
- **DocumentElements table** - for document content (Text, Image, File elements)

---

## ?? QUICK START: Deploy to Azure SQL (15 minutes)

### **Prerequisites**
- ? Azure SQL Database created
- ? SQL Server: `warrancy-sql-server.database.windows.net`
- ? Database: `warrancy-db`
- ? Authentication: Both SQL and Microsoft Entra
- ? Your SQL admin password ready

### **Step 1: Apply Migrations** ?? 2 minutes

Run this PowerShell script:
```powershell
.\apply-azure-migrations.ps1 -SqlPassword "YOUR_ACTUAL_SQL_PASSWORD"
```

**Expected Output:**
```
? Connection to Azure SQL server successful!
? Migrations applied successfully!
```

### **Step 2: Add Connection String to App Service** ?? 3 minutes

1. **Azure Portal** ? App Services ? [Your app] ? Configuration ? Connection strings
2. Click **"+ New connection string"**
3. Enter:
   ```
   Name: DefaultConnection
   Value: Server=tcp:warrancy-sql-server.database.windows.net,1433;Initial Catalog=warrancy-db;Persist Security Info=False;User ID=warrancyadmin;Password=YOUR_PASSWORD;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
   Type: SQLAzure
   ```
4. Click OK, then Save

### **Step 3: Deploy & Test** ?? 10 minutes

1. **Deploy:** Right-click project ? Publish
2. **Test:** Login to MAUI app and create a warranty
3. **Verify:** Azure Portal ? SQL Database ? Query editor ? `SELECT * FROM Users;`

**Done!** ??

---

## ?? Detailed Setup Instructions

### **Step 1: Create Azure SQL Database**

#### A. **Via Azure Portal** (Recommended for first-time setup)

1. **Navigate to Azure Portal**
   - Go to [https://portal.azure.com](https://portal.azure.com)
   - Sign in with your Azure account

2. **Create SQL Database**
   - Click **"Create a resource"** ? Search **"SQL Database"** ? Click **"Create"**

3. **Basic Configuration**
   ```
   Resource Group: [Your existing resource group or create new]
   Database Name: warrancy-db
   Server: Click "Create new"
   ```

4. **SQL Server Configuration**
   ```
   Server name: warrancy-sql-server (must be globally unique)
   Location: [Same region as your App Service, e.g., East US]
   
   ? Authentication method: Use both SQL and Microsoft Entra authentication
   
   SQL Authentication:
   Server admin login: warrancyadmin
   Password: [Create strong password - SAVE THIS!]
   Confirm password: [Repeat password]
   
   Microsoft Entra Authentication:
   Set Entra admin: [Your Azure account - usually auto-filled]
   ```

   **Why both?**
   - ? **SQL Auth:** For local development, EF migrations, and emergency access
   - ? **Entra Auth:** For production App Service (Managed Identity) and enhanced security
   - ? **Flexibility:** Easy migration path from SQL-only to Entra-only later

5. **Compute + Storage**
   ```
   Workload environment: Development
   
   Service tier: 
   - For Dev/Test: Basic (5 DTUs, 2GB) - ~$5/month
   - For Production: Standard S0 (10 DTUs, 250GB) - ~$15/month
   
   ? Choose "Basic" for now, you can scale up later
   ```

6. **Networking Tab**
   ```
   Connectivity method: Public endpoint
   
   Firewall rules:
   ? Allow Azure services and resources to access this server (REQUIRED for App Service)
   ? Add current client IP address (for your local development)
   ```

7. **Additional Settings**
   ```
   Data source: None (blank database)
   Collation: SQL_Latin1_General_CP1_CI_AS (default)
   ```

8. **Review + Create**
   - Review your configuration
   - Click **"Create"**
   - Wait 5-10 minutes for deployment

---

### **Step 2: Get Azure SQL Connection String**

1. **Navigate to your database**
   - Azure Portal ? SQL databases ? `warrancy-db`

2. **Get connection string**
   - Click **"Connection strings"** in left menu
   - Copy the **ADO.NET (SQL authentication)** connection string
   - It looks like:
   ```
   Server=tcp:warrancy-sql-server.database.windows.net,1433;Initial Catalog=warrancy-db;Persist Security Info=False;User ID=warrancyadmin;Password={your_password};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
   ```

3. **Replace `{your_password}` with your actual password**

---

### **Step 3: Apply Migrations to Azure SQL Database**

#### **Option A: Using the PowerShell Script** (Recommended - Easiest)

Run the provided script:
```powershell
.\apply-azure-migrations.ps1 -SqlPassword "YOUR_ACTUAL_PASSWORD"
```

The script will:
- ? Test connection to Azure SQL
- ? Set environment variable temporarily
- ? Check EF Core tools are installed
- ? Run migrations
- ? Verify success
- ? Provide clear error messages if something fails

**Expected Output:**
```
========================================
Azure SQL Database Setup
========================================

Configuration:
  Server: warrancy-sql-server.database.windows.net
  Database: warrancy-db
  User: warrancyadmin

Step 1: Testing connection to Azure SQL...
? Connection to Azure SQL server successful!

Step 2: Setting connection string...
? Connection string set for this session

Step 3: Checking EF Core tools...
? EF Core tools already installed

Step 4: Applying migrations to Azure SQL...
   This may take a minute...

? Migrations applied successfully!

========================================
Setup Complete!
========================================
```

#### **Option B: Manual Method** (Alternative)

1. **Set environment variable** (temporary - for this session only):
   
   **PowerShell:**
   ```powershell
   $env:ConnectionStrings__DefaultConnection="Server=tcp:warrancy-sql-server.database.windows.net,1433;Initial Catalog=warrancy-db;Persist Security Info=False;User ID=warrancyadmin;Password=YOUR_ACTUAL_PASSWORD;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
   ```

2. **Run migrations** (in the same terminal session):
   ```bash
   dotnet ef database update
   ```

3. **Verify success** - You should see output similar to:
   ```
   Applying migration '20251101145809_InitialCreate'.
   Done.
   ```

---

### **Step 4: Configure Azure App Service**

1. **Navigate to your App Service**
   - Azure Portal ? App Services ? [Your WarrancyBackend app]

2. **Add Connection String as Environment Variable**
   - Click **"Configuration"** ? **"Connection strings"**
   - Click **"+ New connection string"**
   
   ```
   Name: DefaultConnection
   Value: Server=tcp:warrancy-sql-server.database.windows.net,1433;Initial Catalog=warrancy-db;Persist Security Info=False;User ID=warrancyadmin;Password=YOUR_ACTUAL_PASSWORD;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
   Type: SQLAzure
   ```

   - Click **"OK"**
   - Click **"Save"** at the top
   - Click **"Continue"** when prompted (app will restart)

3. **Verify Configuration**
   - App Service will automatically inject this as `ConnectionStrings__DefaultConnection`
   - Your app will use this in production, and `appsettings.Development.json` locally

---

### **Step 5: Deploy Your Backend**

**Option A: Via Visual Studio** (Recommended)

1. Right-click **"WarrancyBackend"** project
2. Click **"Publish"**
3. Click **"Publish"** button (if profile exists)
4. Wait for deployment to complete

**Option B: Via Azure CLI**
```powershell
az webapp up --name [your-app-service-name] --resource-group [your-resource-group]
```

---

### **Step 6: Test Your Setup**

#### **1. Check App Service logs:**
- Azure Portal ? App Service ? Log stream
- Look for: `[Database] Using connection: Azure SQL`
- Should see NO database errors

#### **2. Test from MAUI app:**
- Login to your app
- Try creating a warranty
- Should work! ?

#### **3. Verify data in Azure SQL:**
- Azure Portal ? SQL databases ? warrancy-db
- Click **"Query editor"**
- Login with SQL authentication: `warrancyadmin` / [your password]
- Run queries:
```sql
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE';
SELECT * FROM Users;
SELECT * FROM Documents;
SELECT * FROM __EFMigrationsHistory;
```

---

## ?? Security Best Practices

### **1. Connection String Security**

? **DO:**
- Store production connection string in Azure App Service Configuration (encrypted)
- Use environment variables for local development
- **Your `.gitignore` is already updated** to exclude `appsettings.json`
- Consider using Azure Key Vault for production

? **DON'T:**
- Commit production passwords to Git
- Share connection strings publicly
- Use weak SQL admin passwords

### **2. What's Protected**

Your `.gitignore` now includes:
```gitignore
# User secrets
**/appsettings.json
**/appsettings.Production.json
!**/appsettings.Development.json
```

**This means:**
- ? `appsettings.Development.json` - Safe to commit (uses LocalDB, no passwords)
- ? `appsettings.json` - NOT committed (has production password placeholder)
- ? All scripts - Safe to commit (no passwords in them)

---

## ?? Connection String Decision Guide

### **Which Connection String Should I Use?**

#### **For Right Now (Development & Initial Deployment):**

? **Use: ADO.NET (SQL authentication)**

```
Server=tcp:warrancy-sql-server.database.windows.net,1433;
Initial Catalog=warrancy-db;
User ID=warrancyadmin;
Password=YOUR_PASSWORD;
Encrypt=True;
```

**Why?**
- ? Works immediately
- ? EF migrations work out of the box
- ? Easy to test and debug
- ? No additional Azure configuration needed

**Use for:**
- Running migrations
- Initial App Service deployment
- Local testing against Azure SQL

---

#### **For Later (Production with Managed Identity):**

?? **Use: ADO.NET (Microsoft Entra passwordless authentication)**

```
Server=tcp:warrancy-sql-server.database.windows.net,1433;
Initial Catalog=warrancy-db;
Authentication=Active Directory Default;
Encrypt=True;
```

**?? This requires additional setup:**
1. Install `Azure.Identity` package
2. Enable Managed Identity on App Service
3. Grant database permissions to Managed Identity
4. Update `Program.cs` code

See "Migrate to Managed Identity" section below for details.

---

## ?? Optional: Migrate to Managed Identity (Future Enhancement)

When you're ready to use Microsoft Entra authentication with Managed Identity for maximum security:

### **Phase 1: Enable Managed Identity**

1. **Enable in App Service:**
   ```bash
   az webapp identity assign \
     --resource-group warrancy-rg \
     --name your-app-service-name
   ```

2. **Get Managed Identity Object ID:**
   ```bash
   az webapp identity show \
     --resource-group warrancy-rg \
     --name your-app-service-name \
     --query principalId -o tsv
   ```

3. **Grant Database Access:**
   - Connect to Azure SQL using Azure Portal Query Editor
   - Login with SQL authentication: `warrancyadmin` / [password]
   - Run these SQL commands:
   ```sql
   -- Create user from Managed Identity
   CREATE USER [your-app-service-name] FROM EXTERNAL PROVIDER;
   
   -- Grant permissions
   ALTER ROLE db_datareader ADD MEMBER [your-app-service-name];
   ALTER ROLE db_datawriter ADD MEMBER [your-app-service-name];
   ALTER ROLE db_ddladmin ADD MEMBER [your-app-service-name];
   ```

### **Phase 2: Install Required Package**

```bash
dotnet add package Azure.Identity
```

### **Phase 3: Update Program.cs**

Add this at the top:
```csharp
using Azure.Identity;
```

Update DbContext configuration:
```csharp
builder.Services.AddDbContext<WarrancyDbContext>(options =>
{
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        // Use Managed Identity in production
        if (builder.Environment.IsProduction() && 
            connectionString.Contains("Active Directory"))
        {
            sqlOptions.UseAzureAuthenticationProvider(new DefaultAzureCredential());
        }
        
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
    });
});
```

### **Phase 4: Update Connection String**

Update App Service configuration to use passwordless connection:
```
Name: DefaultConnection
Value: Server=tcp:warrancy-sql-server.database.windows.net,1433;Initial Catalog=warrancy-db;Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
Type: SQLAzure
```

### **Benefits of Managed Identity:**
- ? No passwords stored anywhere
- ? Automatic credential rotation (tokens expire hourly)
- ? Enhanced security audit trail
- ? Zero-trust architecture compliance
- ? Microsoft's recommended best practice

**Keep SQL authentication as backup for:**
- Emergency access
- Running migrations locally
- Troubleshooting

---

## ?? Database Migrations Workflow

### **Creating New Migrations** (when you change models):

1. **Make changes to your models** (e.g., add a new property to `Warranty.cs`)

2. **Create migration:**
   ```bash
   dotnet ef migrations add AddPropertyToWarranty
   ```

3. **Review generated migration** in `Migrations/` folder

4. **Apply locally:**
   ```bash
   dotnet ef database update
   ```

5. **Apply to Azure:**
   ```bash
   # Use the PowerShell script
   .\apply-azure-migrations.ps1 -SqlPassword "YOUR_PASSWORD"
   
   # Or manually:
   $env:ConnectionStrings__DefaultConnection="[Azure connection string]"
   dotnet ef database update
   ```

---

## ?? Troubleshooting

### **Issue 1: "Cannot open server" error**

**Cause:** Firewall blocking your IP

**Fix:**
1. Azure Portal ? SQL Server (warrancy-sql-server) ? Networking
2. Under "Firewall rules", click **"Add client IP"**
3. Click **"Save"**
4. Wait 30 seconds and retry

---

### **Issue 2: "Login failed for user 'warrancyadmin'"**

**Cause:** Wrong password in connection string

**Fix:**
1. Verify password is correct
2. Check for typos or special characters
3. If needed, reset password in Azure Portal:
   - SQL Server ? Reset password
   - Use the new password in your script

---

### **Issue 3: App Service can't connect to database**

**Cause:** Missing firewall rule for Azure services

**Fix:**
1. Azure Portal ? SQL Server ? Networking
2. Under "Exceptions", ensure **"Allow Azure services and resources to access this server"** is **ON**
3. Click **"Save"**
4. Restart your App Service

---

### **Issue 4: "The INSERT statement conflicted with the FOREIGN KEY constraint" (User not found)**

**This is expected on first login!**

**What's happening:**
- Your `UserSyncMiddleware` creates users automatically
- On first login, the user gets created
- Then your warranty can be saved

**Solution:**
- Check App Service logs for: `[UserSync] ? Created new user`
- Try the operation again (should work on second attempt)
- If middleware isn't running, see `DATABASE_USER_SYNC_FIX.md`

---

## ?? Monitoring & Performance

### **Useful SQL Queries:**

```sql
-- Check tables created
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE';

-- Check row counts
SELECT 
    t.NAME AS TableName,
    p.rows AS RowCount
FROM 
    sys.tables t
INNER JOIN      
    sys.indexes i ON t.OBJECT_ID = i.object_id
INNER JOIN 
    sys.partitions p ON i.object_id = p.OBJECT_ID AND i.index_id = p.index_id
WHERE 
    t.is_ms_shipped = 0
GROUP BY t.Name, p.Rows
ORDER BY t.Name;

-- Check applied migrations
SELECT * FROM __EFMigrationsHistory ORDER BY MigrationId;

-- Check recent documents
SELECT TOP 10 * FROM Documents ORDER BY CreatedAt DESC;

-- Check users
SELECT Id, Email, Name, ExternalProvider FROM Users;
```

### **Monitor App Service Logs:**
```bash
# Via Azure CLI
az webapp log tail --name your-app-name --resource-group your-resource-group

# Via Portal
Azure Portal ? App Service ? Log stream
```

---

## ?? Cost Management

### **Pricing Estimates:**

| Tier | DTUs | Storage | Price/month (approx.) |
|------|------|---------|----------------------|
| Basic | 5 | 2 GB | ~$5 |
| Standard S0 | 10 | 250 GB | ~$15 |
| Standard S1 | 20 | 250 GB | ~$30 |
| Standard S2 | 50 | 250 GB | ~$75 |

**Recommendations:**
- **Development:** Basic tier (sufficient for testing)
- **Production (< 1000 users):** Standard S0
- **Production (> 1000 users):** Standard S1 or higher

**Cost Optimization:**
- Use **Azure Reserved Capacity** (1-3 year commitment) for 40% discount
- Set up **auto-pause** for development databases (when inactive)
- Monitor with **Azure Cost Management**

---

## ? Deployment Checklist

Before going to production:

- [ ] Azure SQL Database created with **both SQL and Entra authentication**
- [ ] Firewall rules configured (Azure services + your IP)
- [ ] Ran `apply-azure-migrations.ps1` successfully
- [ ] Migrations applied (saw "? Migrations applied successfully!")
- [ ] Connection string added to App Service Configuration
- [ ] Backend deployed to Azure
- [ ] App Service logs show no database errors
- [ ] Can login to MAUI app
- [ ] Can create warranty/contract from MAUI app
- [ ] Data persists after app restart
- [ ] Verified data in Azure SQL Query editor
- [ ] `.gitignore` updated to exclude secrets ?
- [ ] No production passwords committed to Git
- [ ] (Optional) Managed Identity configured for production

---

## ?? Useful Resources

- [Azure SQL Database Documentation](https://learn.microsoft.com/en-us/azure/azure-sql/database/)
- [Entity Framework Core Migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
- [Azure App Service Configuration](https://learn.microsoft.com/en-us/azure/app-service/configure-common)
- [Connection String Formats](https://www.connectionstrings.com/sql-server/)
- [Azure SQL with Managed Identity](https://learn.microsoft.com/en-us/azure/app-service/tutorial-connect-msi-sql-database)

---

## ?? Quick Commands Reference

### **Apply Migrations to Azure:**
```powershell
.\apply-azure-migrations.ps1 -SqlPassword "YourPassword"
```

### **Apply Migrations Locally (LocalDB):**
```powershell
.\migrate-database.ps1
```

### **Deploy to Azure:**
```powershell
# Visual Studio: Right-click project ? Publish

# Or via CLI:
az webapp up --name [app-name] --resource-group [rg-name]
```

### **Check EF Core Tools:**
```bash
dotnet tool list --global
dotnet tool install --global dotnet-ef  # If not installed
```

### **Create New Migration:**
```bash
dotnet ef migrations add MigrationName
dotnet ef database update
```

---

## ?? Summary

**What you have now:**
- ? Entity Framework Core fully configured
- ? Local database created and working (LocalDB)
- ? Repositories using real database instead of in-memory storage
- ? Migrations ready to deploy to Azure
- ? `apply-azure-migrations.ps1` script for easy deployment
- ? Connection string configuration for both local and Azure
- ? `.gitignore` updated for security
- ? **Support for both SQL and Microsoft Entra authentication**
- ? **Migration path to Managed Identity when ready**

**Your deployment workflow:**
1. Run `apply-azure-migrations.ps1` with your SQL password
2. Add connection string to App Service Configuration
3. Deploy your backend
4. Test from MAUI app
5. Verify data in Azure SQL Query editor

**Time to complete:** ~15 minutes

---

**Last Updated:** 2025-01-15  
**Status:** ? Ready for Azure Deployment  
**Next Action:** Run `.\apply-azure-migrations.ps1 -SqlPassword "YOUR_PASSWORD"`

?? **You're ready to deploy to Azure SQL!**
