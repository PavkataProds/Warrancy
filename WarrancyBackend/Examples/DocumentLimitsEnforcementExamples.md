# Document Limits Enforcement Examples

This file contains code examples showing how to enforce subscription limits in your controllers.
**Note:** These are examples only - not actual controllers. Integrate these patterns into your existing controllers.

## Example 1: Enforce Document Limit When Creating

```csharp
[HttpPost]
[Authorize]
public async Task<IActionResult> CreateWarranty([FromBody] CreateWarrantyRequest request)
{
    // Get authenticated user
    var email = User.FindFirstValue("email") ?? User.FindFirstValue("preferred_username");
    var user = await _userRepository.GetByEmailAsync(email);
    
    if (user == null)
    {
        return NotFound(new { error = "User not found" });
    }

    // ? CHECK DOCUMENT LIMIT
    if (!user.CanUploadMoreDocuments())
    {
        var limit = user.GetDocumentLimit();
        _logger.LogWarning("User {Email} reached document limit ({Limit})", email, limit);
        
        return BadRequest(new
        {
            error = "Document limit reached",
            message = $"You've reached your document limit of {limit}. Upgrade to Premium to add more documents.",
            currentCount = user.Documents?.Count ?? 0,
            limit = limit,
            upgradeRequired = true,
            upgradeTier = "Premium"
        });
    }

    // Create warranty...
    var warranty = new Warranty
    {
        OwnerId = user.Id,
        ProductName = request.ProductName,
        // ... other properties
    };
    
    await _warrantyRepository.AddAsync(warranty);
    return CreatedAtAction(nameof(GetWarranty), new { id = warranty.Id }, warranty);
}
```

## Example 2: Check Storage Limit Before Upload

```csharp
[HttpPost("upload")]
[Authorize]
public async Task<IActionResult> UploadImage([FromForm] IFormFile file)
{
    var email = User.FindFirstValue("email") ?? User.FindFirstValue("preferred_username");
    var user = await _userRepository.GetByEmailAsync(email);
    
    if (user == null)
    {
        return NotFound(new { error = "User not found" });
    }

    // Calculate file size in MB
    var fileSizeMB = file.Length / (1024.0 * 1024.0);
    
    // Get current storage usage (you'd implement this properly)
    var documents = await _documentService.GetDocumentsByOwnerAsync(user.Id);
    var currentUsageMB = CalculateStorageUsage(documents);
    
    var storageLimitMB = user.GetStorageLimitMB();

    // ? CHECK STORAGE LIMIT
    if (currentUsageMB + fileSizeMB > storageLimitMB)
    {
        _logger.LogWarning("User {Email} storage limit exceeded ({Current}MB + {File}MB > {Limit}MB)", 
            email, currentUsageMB, fileSizeMB, storageLimitMB);
        
        return BadRequest(new
        {
            error = "Storage limit exceeded",
            message = $"This upload would exceed your storage limit of {storageLimitMB}MB. Upgrade to Premium for more space!",
            currentUsageMB = Math.Round(currentUsageMB, 1),
            fileSizeMB = Math.Round(fileSizeMB, 1),
            limitMB = storageLimitMB,
            upgradeRequired = true,
            upgradeTier = "Premium"
        });
    }

    // Upload file...
    await _blobStorageService.UploadImageAsync(file.OpenReadStream(), file.FileName);
    return Ok(new { message = "File uploaded successfully" });
}
```

## Example 3: Restrict Custom Templates to Premium

```csharp
[HttpPost("templates/custom")]
[Authorize]
public async Task<IActionResult> CreateCustomTemplate([FromBody] CustomTemplateRequest request)
{
    var email = User.FindFirstValue("email") ?? User.FindFirstValue("preferred_username");
    var user = await _userRepository.GetByEmailAsync(email);
    
    if (user == null)
    {
        return NotFound(new { error = "User not found" });
    }

    // ? CHECK CUSTOM TEMPLATE ACCESS
    if (!user.CanUseCustomTemplates())
    {
        _logger.LogWarning("User {Email} attempted to create custom template (Free tier)", email);
        
        return Unauthorized(new
        {
            error = "Custom templates not available",
            message = "Custom templates are a Premium feature. Upgrade to create your own templates!",
            currentTier = user.SubscriptionTier.ToString(),
            upgradeRequired = true,
            upgradeTier = "Premium"
        });
    }

    // Create custom template...
    return Ok(new { message = "Custom template created successfully" });
}
```

## Example 4: Restrict Advanced Features to Enterprise

```csharp
[HttpGet("analytics/advanced")]
[Authorize]
public async Task<IActionResult> GetAdvancedAnalytics()
{
    var email = User.FindFirstValue("email") ?? User.FindFirstValue("preferred_username");
    var user = await _userRepository.GetByEmailAsync(email);
    
    if (user == null)
    {
        return NotFound(new { error = "User not found" });
    }

    // ? CHECK ADVANCED FEATURES ACCESS
    if (!user.CanUseAdvancedFeatures())
    {
        _logger.LogWarning("User {Email} attempted to access advanced analytics ({Tier})", email, user.SubscriptionTier);
        
        return Unauthorized(new
        {
            error = "Advanced analytics not available",
            message = "Advanced analytics are an Enterprise feature. Contact us to upgrade!",
            currentTier = user.SubscriptionTier.ToString(),
            upgradeRequired = true,
            upgradeTier = "Enterprise"
        });
    }

    // Return advanced analytics...
    var analytics = await _analyticsService.GetAdvancedAnalyticsAsync(user.Id);
    return Ok(analytics);
}
```

## Example 5: Display Subscription Status in UI

```csharp
[HttpGet("me/subscription")]
[Authorize]
public async Task<IActionResult> GetMySubscriptionStatus()
{
    var email = User.FindFirstValue("email") ?? User.FindFirstValue("preferred_username");
    var user = await _userRepository.GetByEmailAsync(email);
    
    if (user == null)
    {
        return NotFound(new { error = "User not found" });
    }

    var documents = await _documentService.GetDocumentsByOwnerAsync(user.Id);
    
    return Ok(new
    {
        tier = user.SubscriptionTier.ToString(),
        isActive = user.IsSubscriptionActive,
        expiresAt = user.SubscriptionExpiresAt,
        daysRemaining = user.GetSubscriptionDaysRemaining(),
        isExpiringSoon = user.IsSubscriptionExpiringSoon(),
        
        storage = new
        {
            usedMB = CalculateStorageUsage(documents),
            limitMB = user.GetStorageLimitMB(),
            percentUsed = /* calculate */,
            isNearLimit = /* calculate */
        },
        
        documents = new
        {
            count = user.Documents?.Count ?? 0,
            limit = user.GetDocumentLimit(),
            canUploadMore = user.CanUploadMoreDocuments()
        },
        
        features = new
        {
            customTemplates = user.CanUseCustomTemplates(),
            advancedFeatures = user.CanUseAdvancedFeatures()
        }
    });
}
```

## Helper Methods

```csharp
private double CalculateStorageUsage(IEnumerable<Document> documents)
{
    // Implement actual storage calculation
    // This is a simplified example
    double totalMB = 0;
    
    foreach (var doc in documents)
    {
        // Calculate size of images
        foreach (var element in doc.Elements.OfType<ImageElement>())
        {
            // You'd query actual blob size from Azure
            totalMB += 2.0; // Estimate 2MB per image
        }
        
        // Calculate size of files
        foreach (var element in doc.Elements.OfType<FileElement>())
        {
            totalMB += 5.0; // Estimate 5MB per file
        }
    }
    
    return totalMB;
}
```

## Integration Steps

1. **Add to Existing Controllers:**
   - Add the limit checks to `WarrantiesController`, `ContractsController`, etc.
   - Use before creating/updating documents

2. **Add to BlobStorageController:**
   - Check storage limits before allowing uploads
   - Return clear error messages with upgrade prompts

3. **Create New Endpoints:**
   - Add `/api/users/me/subscription` for frontend to display status
   - Add analytics endpoints protected by enterprise check

4. **Update Error Responses:**
   - Include `upgradeRequired: true` flag
   - Include `upgradeTier` to show which tier they need
   - Include usage details (current count, limit, etc.)

## Testing

```bash
# Test document limit (free user - limit 5)
curl -X POST https://localhost:7292/api/warranties \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"productName":"Test","category":"Electronics",...}'

# Expected response when limit reached:
{
  "error": "Document limit reached",
  "message": "You've reached your document limit of 5. Upgrade to Premium to add more documents.",
  "currentCount": 5,
  "limit": 5,
  "upgradeRequired": true,
  "upgradeTier": "Premium"
}
```
