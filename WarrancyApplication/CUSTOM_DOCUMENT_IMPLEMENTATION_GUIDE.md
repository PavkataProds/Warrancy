# Custom Document Implementation Guide

## ?? Overview

This guide provides a comprehensive roadmap for implementing the **Custom Document** feature in the Warrancy application. This feature allows PRO users to create custom document templates with their own fields and structure.

---

## ?? Feature Requirements

### Core Functionality
- **Template Creation**: Users can create reusable document templates
- **Custom Fields**: Support for various field types (text, number, date, dropdown, etc.)
- **Field Validation**: Ensure data integrity with validation rules
- **Template Management**: Edit, delete, and organize templates
- **Instance Creation**: Create document instances from templates
- **PRO Feature**: Locked behind PRO membership tier

---

## ??? Architecture Overview

### Backend Components

#### 1. **Document Model** (`WarrancyBackend/Document/Type/TemplatedDocument.cs`)
- Already exists with basic structure
- Inherits from base `Document` class
- Current properties:
  ```csharp
  public required string TemplateName { get; set; }
  ```

#### 2. **Template Model** (NEW - needs to be created)
**Location**: `WarrancyBackend/Document/Template/DocumentTemplate.cs`

```csharp
public class DocumentTemplate
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public Guid OwnerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<TemplateField> Fields { get; set; }
    public bool IsShared { get; set; } // For future template marketplace
}

public class TemplateField
{
    public Guid Id { get; set; }
    public string FieldName { get; set; }
    public string FieldLabel { get; set; }
    public FieldType Type { get; set; }
    public bool IsRequired { get; set; }
    public int Order { get; set; }
    public string? DefaultValue { get; set; }
    public string? ValidationRules { get; set; } // JSON for complex validation
    public FieldOptions? Options { get; set; } // For dropdown/select fields
}

public enum FieldType
{
    Text,
    Number,
    Date,
    Dropdown,
    MultiSelect,
    Boolean,
    Email,
    Phone,
    Url,
    TextArea,
    Currency
}

public class FieldOptions
{
    public List<string> DropdownValues { get; set; }
    public string? Placeholder { get; set; }
    public int? MinLength { get; set; }
    public int? MaxLength { get; set; }
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
}
```

#### 3. **Database Context Updates** (`WarrancyBackend/Data/WarrancyDbContext.cs`)
Add DbSets:
```csharp
public DbSet<DocumentTemplate> Templates { get; set; }
public DbSet<TemplateField> TemplateFields { get; set; }
```

Configure relationships:
```csharp
modelBuilder.Entity<DocumentTemplate>()
    .HasMany(t => t.Fields)
    .WithOne()
    .HasForeignKey("TemplateId")
    .OnDelete(DeleteBehavior.Cascade);

modelBuilder.Entity<TemplatedDocument>()
    .HasOne<DocumentTemplate>()
    .WithMany()
    .HasForeignKey(d => d.TemplateName) // Consider changing to TemplateId
    .IsRequired(false);
```

#### 4. **Repository Layer** (NEW)
**Location**: `WarrancyBackend/Repositories/TemplateRepository.cs`

```csharp
public interface ITemplateRepository
{
    Task<DocumentTemplate?> GetByIdAsync(Guid id);
    Task<IEnumerable<DocumentTemplate>> GetByOwnerIdAsync(Guid ownerId);
    Task<IEnumerable<DocumentTemplate>> GetAllAsync();
    Task AddAsync(DocumentTemplate template);
    Task UpdateAsync(DocumentTemplate template);
    Task DeleteAsync(Guid id);
}
```

#### 5. **Service Layer** (NEW)
**Location**: `WarrancyBackend/Services/TemplateService.cs`

- Template CRUD operations
- Field validation logic
- Template duplication
- Template sharing (future feature)

#### 6. **API Controller** (NEW)
**Location**: `WarrancyBackend/Controllers/TemplatesController.cs`

Endpoints needed:
```
GET    /api/templates              - Get all templates for user
GET    /api/templates/{id}         - Get specific template
POST   /api/templates              - Create new template
PUT    /api/templates/{id}         - Update template
DELETE /api/templates/{id}         - Delete template
POST   /api/templates/{id}/duplicate - Duplicate template
GET    /api/templates/shared       - Get shared templates (future)
```

---

### Frontend Components

#### 1. **Models** (`Models/Types/TemplatedDocument.cs` & `Models/Types/DocumentTemplate.cs`)
Mirror backend models with proper serialization attributes.

#### 2. **API Client** (NEW)
**Location**: `Services/TemplateApiClient.cs`

```csharp
public class TemplateApiClient : BaseApiClient
{
    public async Task<List<DocumentTemplate>> GetUserTemplatesAsync(Guid userId);
    public async Task<DocumentTemplate?> GetTemplateByIdAsync(Guid id);
    public async Task<Guid?> CreateTemplateAsync(DocumentTemplate template);
    public async Task<bool> UpdateTemplateAsync(DocumentTemplate template);
    public async Task<bool> DeleteTemplateAsync(Guid id);
    public async Task<Guid?> DuplicateTemplateAsync(Guid id);
}
```

#### 3. **Repository** (NEW)
**Location**: `Models/TemplateRepository.cs`

- Local template caching
- Observable collection for UI binding
- CRUD operations via API client

#### 4. **Template Builder Page** (NEW - CRITICAL)
**Location**: `Views/Templates/TemplateBuilderPage.xaml(.cs)`

**Features:**
- Template name and description input
- Add/remove/reorder fields
- Field configuration (type, label, required, validation)
- Live preview of template
- Save/Cancel actions
- Drag-and-drop field reordering

**UI Components:**
- Field type picker
- Validation rule configurator
- Field order manager
- Template preview section

#### 5. **Template List Page** (NEW)
**Location**: `Views/Templates/TemplateListPage.xaml(.cs)`

**Features:**
- List all user's templates
- Search and filter templates
- Edit/Delete/Duplicate actions
- Create new template button
- Template usage statistics

#### 6. **Create Document from Template Page** (NEW)
**Location**: `Views/Add/AddTemplatedDocumentPage.xaml(.cs)`

**Features:**
- Select template from list
- Dynamic form generation based on template fields
- Field validation
- File attachments support
- Save document instance

#### 7. **Edit Templated Document Page** (NEW)
**Location**: `Views/Edit/EditTemplatedDocumentPage.xaml(.cs)`

- Same as Add page but with pre-populated data
- Cannot change template structure (only values)

#### 8. **Update AddDocumentModal** (`Views/Shared/AddDocumentModal.xaml`)
- Replace "Custom Template" placeholder with actual navigation
- Check for PRO membership before allowing access
- Show upgrade prompt for free users

---

## ?? Implementation Steps

### Phase 1: Backend Foundation (Estimated: 4-6 hours)

1. **Create Template Models**
   - Create `DocumentTemplate.cs` and related classes
   - Define all field types and validation options
   - Add proper data annotations

2. **Update Database Context**
   - Add DbSets for templates
   - Configure relationships
   - Create and run migration

3. **Implement Repository**
   - Create `ITemplateRepository` interface
   - Implement `TemplateRepository` class
   - Add unit tests

4. **Create Service Layer**
   - Implement `TemplateService`
   - Add validation logic
   - Handle template operations

5. **Build API Controller**
   - Create all endpoints
   - Add authentication/authorization
   - Test with Postman/Swagger

### Phase 2: Frontend Foundation (Estimated: 3-4 hours)

1. **Create Frontend Models**
   - Mirror backend models
   - Add JSON serialization
   - Create view models

2. **Implement API Client**
   - Create `TemplateApiClient`
   - Implement all CRUD methods
   - Add error handling

3. **Create Repository**
   - Implement `TemplateRepository`
   - Add caching logic
   - Create observable collections

### Phase 3: Template Builder UI (Estimated: 8-10 hours)

1. **Create Template Builder Page**
   - Design XAML layout
   - Implement field management
   - Add drag-and-drop reordering

2. **Field Configuration Components**
   - Create field type selector
   - Build validation rule UI
   - Implement options configurator

3. **Template Preview**
   - Build live preview component
   - Show how form will appear
   - Update on field changes

### Phase 4: Template Usage (Estimated: 6-8 hours)

1. **Template List Page**
   - Display user templates
   - Add search/filter
   - Implement actions (edit/delete/duplicate)

2. **Add Document from Template**
   - Dynamic form generation
   - Field validation
   - Save logic

3. **Edit Templated Documents**
   - Load existing data
   - Update logic
   - Validation

### Phase 5: Integration (Estimated: 4-6 hours)

1. **Update AllItemsPage**
   - Add filter for templated documents
   - Display templated documents in list
   - Add icon/styling

2. **Update HomePage**
   - Include templated documents in recent list
   - Update statistics

3. **Update AddDocumentModal**
   - Connect "Custom Template" option
   - Add PRO check
   - Navigate to template selection

### Phase 6: PRO Membership Integration (Estimated: 2-3 hours)

1. **Add PRO Check**
   - Check membership tier
   - Show upgrade prompt for free users
   - Lock feature behind paywall

2. **Membership Service** (if not exists)
   - Create membership check service
   - Add upgrade flow placeholder

---

## ?? UI/UX Considerations

### Design Guidelines

1. **Template Builder**
   - Use drag-and-drop for intuitive field ordering
   - Show field preview as user configures
   - Use icons for field types (?? text, ?? number, ?? date, etc.)
   - Provide field type descriptions/tooltips

2. **Dynamic Form Generation**
   - Match existing app styling (dark theme, gradients)
   - Responsive field rendering
   - Clear validation messages
   - Field grouping support (future enhancement)

3. **Template Management**
   - Card-based template list
   - Template usage count
   - Last modified date
   - Quick actions (edit/delete/duplicate)

### Color Scheme (Match Existing)
```csharp
TemplatedDocumentColor = Color.FromArgb("#10b981") // Green/teal
```

### Icons
- Template: ?? or ??
- Custom field: ??
- Add field: ?
- Delete field: ???
- Reorder: ?

---

## ?? Data Storage Strategy

### Template Storage
- Templates stored in separate `Templates` table
- Fields stored in `TemplateFields` table with foreign key
- JSON serialization for complex validation rules

### Document Instance Storage
- Extend `TemplatedDocument` to include:
  ```csharp
  public Guid TemplateId { get; set; }
  public Dictionary<string, object> FieldValues { get; set; }
  ```
- Store field values as JSON in database
- Maintain template reference for structure

---

## ?? Security Considerations

1. **Authorization**
   - Verify template ownership on all operations
   - Prevent users from accessing others' templates
   - Add PRO membership check

2. **Validation**
   - Server-side validation for all field values
   - Sanitize template names and descriptions
   - Limit number of fields per template

3. **Data Integrity**
   - Validate field types match expected values
   - Handle template deletion gracefully (keep documents)
   - Version templates for breaking changes (future)

---

## ?? Testing Strategy

### Backend Tests
1. **Unit Tests**
   - Template CRUD operations
   - Field validation logic
   - Template duplication

2. **Integration Tests**
   - API endpoint testing
   - Database operations
   - Authorization checks

### Frontend Tests
1. **Manual Testing**
   - Template creation flow
   - Document instance creation
   - Field validation
   - PRO membership check

2. **UI Testing**
   - Field rendering for all types
   - Drag-and-drop functionality
   - Responsive design

---

## ?? Dependencies

### Backend
- No new NuGet packages required (use existing)

### Frontend
- Consider: `CommunityToolkit.Maui` for drag-and-drop (already in use)
- Consider: `Newtonsoft.Json` for complex field serialization (already in use)

---

## ?? Future Enhancements

1. **Template Marketplace**
   - Share templates with community
   - Download pre-built templates
   - Template ratings/reviews

2. **Advanced Field Types**
   - File upload fields
   - Signature fields
   - Location/GPS fields
   - Barcode/QR code fields

3. **Conditional Logic**
   - Show/hide fields based on values
   - Calculated fields
   - Field dependencies

4. **Template Versioning**
   - Track template changes
   - Maintain document compatibility
   - Migration tools

5. **Export/Import**
   - Export templates as JSON
   - Share templates via file
   - Import community templates

---

## ?? Current State Reference

### What's Already Done
? `SimpleFileDocument` feature fully implemented
? Backend structure for `TemplatedDocument` exists
? Base API client infrastructure ready
? Document icons and styling system in place
? AllItemsPage and HomePage support multiple doc types
? Filter and search functionality working

### What Needs to Be Created
? `DocumentTemplate` model and database tables
? Template repository and service
? Templates API controller
? Template builder UI
? Template list page
? Dynamic form generation system
? Templated document add/edit pages
? PRO membership integration

---

## ?? Key Learning Points from SimpleFileDocument Implementation

### Things That Worked Well
1. **Parallel Loading**: Loading all doc types in parallel improved performance
2. **Icon System**: Using `ControlTemplate` for icons is flexible and reusable
3. **Repository Pattern**: Clean separation between API, Repository, and UI
4. **Observable Collections**: Great for UI binding and updates

### Things to Watch Out For
1. **Icon Registration**: Must add icons to both:
   - `DocumentIcons.xaml` (ControlTemplate and DataTemplate)
   - `AllItemsPage.xaml` (ContentView resource and DataTrigger)
2. **Repository Method Names**: Be consistent (e.g., `LoadUserFileDocumentsAsync` vs `LoadUserSimpleFileDocumentsAsync`)
3. **Element Types**: Properly handle `FileElement` vs `ImageElement` in document types
4. **Color Consistency**: Use colors that match the existing design system

---

## ?? Code Examples

### Dynamic Form Generation (Key Challenge)

```csharp
// Example of how to dynamically generate form fields
private void GenerateFormFields(DocumentTemplate template)
{
    FormContainer.Children.Clear();
    
    foreach (var field in template.Fields.OrderBy(f => f.Order))
    {
        View fieldView = field.Type switch
        {
            FieldType.Text => CreateTextEntry(field),
            FieldType.Number => CreateNumberEntry(field),
            FieldType.Date => CreateDatePicker(field),
            FieldType.Dropdown => CreatePicker(field),
            FieldType.Boolean => CreateSwitch(field),
            _ => CreateTextEntry(field)
        };
        
        FormContainer.Children.Add(fieldView);
    }
}

private Entry CreateTextEntry(TemplateField field)
{
    return new Entry
    {
        Placeholder = field.FieldLabel,
        StyleId = field.Id.ToString(),
        // Add validation, styling, etc.
    };
}
```

### Template Validation

```csharp
private bool ValidateTemplateFields(Dictionary<string, object> values, DocumentTemplate template)
{
    foreach (var field in template.Fields)
    {
        if (field.IsRequired && !values.ContainsKey(field.Id.ToString()))
        {
            return false;
        }
        
        if (values.TryGetValue(field.Id.ToString(), out var value))
        {
            // Type-specific validation
            if (!ValidateFieldValue(value, field))
            {
                return false;
            }
        }
    }
    
    return true;
}
```

---

## ?? Success Criteria

### Minimum Viable Product (MVP)
- [ ] Create template with at least 5 field types
- [ ] Save template to database
- [ ] List user's templates
- [ ] Create document instance from template
- [ ] Display templated documents in AllItemsPage
- [ ] Edit templated document values
- [ ] Delete template and documents

### Enhanced Features
- [ ] Drag-and-drop field reordering
- [ ] Field validation rules
- [ ] Template duplication
- [ ] Template search and filter
- [ ] PRO membership check
- [ ] Upgrade prompt for free users

---

## ?? API Endpoint Structure

```
/api/templates
??? GET    /                    -> Get all user templates
??? GET    /{id}               -> Get template by ID
??? POST   /                    -> Create new template
??? PUT    /{id}               -> Update template
??? DELETE /{id}               -> Delete template
??? POST   /{id}/duplicate     -> Duplicate template

/api/documents/templated
??? GET    /                    -> Get all templated documents
??? GET    /{id}               -> Get document by ID
??? POST   /                    -> Create from template
??? PUT    /{id}               -> Update document
??? DELETE /{id}               -> Delete document
```

---

## ?? Pro Tips

1. **Start Small**: Begin with 3-4 basic field types (Text, Number, Date, Boolean)
2. **Test Early**: Test form generation with simple templates first
3. **Reuse Components**: Leverage existing styling and components from other pages
4. **Mobile First**: Ensure touch-friendly UI for field ordering and management
5. **Performance**: Cache templates locally to reduce API calls
6. **User Experience**: Provide clear feedback during template operations

---

## ?? Potential Challenges

1. **Dynamic Form Generation**: Most complex part - requires careful planning
2. **Field Validation**: Handling different validation rules per field type
3. **Data Serialization**: Converting field values to/from JSON reliably
4. **UI Performance**: Large templates with many fields may slow down rendering
5. **Migration Strategy**: Handling changes to template structure after documents exist

---

## ?? Related Files Reference

### Backend Files
- `WarrancyBackend/Document/Document.cs` - Base document class
- `WarrancyBackend/Document/Type/TemplatedDocument.cs` - Templated document (exists)
- `WarrancyBackend/Controllers/DocumentsController.cs` - Document API controller
- `WarrancyBackend/Data/WarrancyDbContext.cs` - Database context

### Frontend Files
- `Models/Types/Document.cs` - Base document model
- `Views/Shared/AddDocumentModal.xaml` - Document type selection
- `Views/Main/AllItemsPage.xaml.cs` - Main documents list
- `Views/Main/HomePage.xaml.cs` - Dashboard
- `Resources/Styles/DocumentIcons.xaml` - Icon definitions

---

## ?? Database Migration Script

```sql
-- Create Templates table
CREATE TABLE Templates (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Description NVARCHAR(500),
    OwnerId UNIQUEIDENTIFIER NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NOT NULL,
    IsShared BIT NOT NULL DEFAULT 0,
    FOREIGN KEY (OwnerId) REFERENCES Users(Id)
);

-- Create TemplateFields table
CREATE TABLE TemplateFields (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TemplateId UNIQUEIDENTIFIER NOT NULL,
    FieldName NVARCHAR(100) NOT NULL,
    FieldLabel NVARCHAR(200) NOT NULL,
    Type INT NOT NULL, -- FieldType enum
    IsRequired BIT NOT NULL,
    [Order] INT NOT NULL,
    DefaultValue NVARCHAR(MAX),
    ValidationRules NVARCHAR(MAX), -- JSON
    Options NVARCHAR(MAX), -- JSON
    FOREIGN KEY (TemplateId) REFERENCES Templates(Id) ON DELETE CASCADE
);

-- Add TemplateId to Documents table
ALTER TABLE Documents 
ADD TemplateId UNIQUEIDENTIFIER NULL,
    FieldValues NVARCHAR(MAX) NULL; -- JSON

-- Add foreign key
ALTER TABLE Documents
ADD CONSTRAINT FK_Documents_Templates 
FOREIGN KEY (TemplateId) REFERENCES Templates(Id);
```

---

## ?? Final Notes

This is a **complex feature** that will significantly enhance the app's flexibility. Take it step by step:

1. **Start with backend** - Get data models and API working first
2. **Build template builder** - This is the most complex UI component
3. **Implement form generation** - Test thoroughly with different field types
4. **Integrate everywhere** - Update existing pages to support templated documents
5. **Add polish** - PRO checks, animations, error handling

**Good luck with the implementation!** ??

---

## ?? Estimated Timeline

- **Backend**: 1-2 days
- **Frontend (Core)**: 2-3 days
- **UI/UX Polish**: 1-2 days
- **Testing & Bug Fixes**: 1-2 days
- **Total**: ~1 week of focused development

---

## ? Pre-Implementation Checklist

Before starting, ensure:
- [ ] Current codebase is stable and compiling
- [ ] Database is backed up
- [ ] PRO membership system is planned/documented
- [ ] Design mockups are approved (if applicable)
- [ ] All team members understand the scope
- [ ] Development branch is created

---

**Document Version**: 1.0  
**Last Updated**: 2024  
**Author**: AI Assistant  
**Status**: Ready for Implementation
