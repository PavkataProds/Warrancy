# Complete Translation String Inventory

All hardcoded user-facing English strings in the WarrancyApplication that need localization.

---

## 1. Navigation & Tabs

**MainTabbedPage.xaml**
| String | Context |
|--------|---------|
| `Home` | Tab title |
| `All Items` | Tab title |
| `Inbox` | Tab title |
| `Profile` | Tab title |

---

## 2. Login / Authentication

**LoginPage.xaml**
| String | Context |
|--------|---------|
| `Warrancy` | App name / brand |
| `Protect What Matters` | Tagline |
| `Store all your warranties securely` | Feature bullet |
| `Get notified before they expire` | Feature bullet |
| `Access from anywhere, anytime` | Feature bullet |
| `Sign In / Register` | Button |
| `Signing you in...` | Loading text |
| `Enterprise-grade security` | Trust badge |
| `By continuing, you agree to our ` | Legal text |
| `Terms of Service` | Link text |
| ` and ` | Connector |
| `Privacy Policy` | Link text |

**LoginPage.xaml.cs**
| String | Context |
|--------|---------|
| `Cancelled` | Alert title |
| `Sign-in was cancelled.` | Alert message |
| `Session Expired` | Alert title |
| `Your previous session has expired. Please sign in again.` | Alert message |
| `Keychain Error Fixed` | Alert title |
| `Keychain configuration has been reset. Please try signing in again.` | Alert message (partial — rest is dynamic) |
| `Try Again` | Alert button |
| `Account Already Exists` | Alert title |
| `Your Apple ID email is already linked to an existing account. Please sign in with Google instead, or use an Apple ID with a different email address.` | Alert message |
| `Sign-In Issue` | Alert title |
| `There was a problem with the cached sign-in data. Please try again.` | Alert message |
| `Authentication Error` | Alert title |
| `Failed to sign in. Please try again.` | Alert message (partial) |
| `Terms of Service` | Alert title |
| `Terms of Service page will be displayed here.` | Alert message |
| `Privacy Policy` | Alert title |
| `Privacy Policy page will be displayed here.` | Alert message |

---

## 3. Home Page

**HomePage.xaml**
| String | Context |
|--------|---------|
| `Retry` | Button |
| `Open Settings` | Button |
| `Manage your documents with style` | Subtitle |
| `Add` | Quick action button |
| `Scan` | Quick action button |
| `Custom` | Quick action button |
| `PRO` | Badge |
| `Expired` | Status badge |
| `Active` | Status badge |
| `Storage` | Stat card title |
| `Document Types` | Stat card title |
| `Documents` | Stat card title / chart legend |
| `Warranty` | Chart legend / document type |
| `Invoice` | Chart legend / document type |
| `Certificate` | Chart legend / document type |
| `Contract` | Chart legend / document type |
| `File` | Chart legend / document type |

**HomePage.xaml.cs**
| String | Context |
|--------|---------|
| `Good Morning` | Greeting |
| `Good Afternoon` | Greeting |
| `Good Evening` | Greeting |
| `No internet connection` | Outage title |
| `Check Wi-Fi or mobile data, then try again.` | Outage message |
| `Server unavailable` | Outage title |
| `Our servers are not responding right now. Try again in a few minutes.` | Outage message |
| `Error` | Alert title |
| `An error occurred. Please try again.` | Alert message |
| `Not Supported` | Alert title |
| `Camera capture is not supported on this device.` | Alert message |
| `Scan Failed` | Alert title |
| `Navigation Error` | Alert title |
| `Storage Full` | Alert title |
| `Premium` | Alert title |
| `Premium membership feature coming soon!` | Alert message |
| `Storage Usage` | Alert title |
| `Upload Error` | Alert title |

---

## 4. All Items Page

**AllItemsPage.xaml**
| String | Context |
|--------|---------|
| `My Archive` | Page title |
| `All your documents` | Subtitle |
| `Search your archive...` | Search placeholder |
| `Status` | Filter section |
| `All` | Filter chip |
| `Active` | Filter chip |
| `Expiring` | Filter chip |
| `Overdue` | Filter chip |
| `More` | Button |
| `Document Type` | Filter section |
| `Warranties` | Filter chip |
| `Contracts` | Filter chip |
| `Invoices` | Filter chip |
| `Certificates` | Filter chip |
| `Templates` | Filter chip |
| `Other` | Filter chip |
| `Retry` | Button |
| `Open Settings` | Button |

**AllItemsPage.xaml.cs**
| String | Context |
|--------|---------|
| `No internet connection` | Outage title |
| `Check Wi‑Fi or mobile data, then try again.` | Outage message |
| `Server unavailable` | Outage title |
| `Our servers are not responding right now. Try again in a few minutes.` | Outage message |
| `Error` | Alert title |
| `You must be logged in to view documents.` | Alert message |
| `Failed to load documents. Please try again.` | Alert message |
| `An error occurred. Please try again.` | Alert message |
| `Failed to open edit page. Please try again.` | Alert message |
| `Delete Document` | Alert title |
| `Are you sure you want to delete this document? This action cannot be undone.` | Alert message |
| `Delete` | Alert button |
| `Cancel` | Alert button |
| `Success` | Alert title |
| `Document deleted successfully.` | Alert message |
| `Failed to delete document. Please try again.` | Alert message |
| `You must be logged in to refresh documents.` | Alert message |
| `Failed to refresh documents. Please try again.` | Alert message |

---

## 5. Inbox Page

**InboxPage.xaml**
| String | Context |
|--------|---------|
| `Inbox` | Page title |
| `Stay on top of your alerts` | Subtitle |
| `All` | Filter tab |
| `Unread` | Filter tab |
| `Expiring` | Filter tab |
| `Fetching your notifications...` | Loading title |
| `This won't take long` | Loading subtitle |
| `All caught up!` | Empty state title |
| `When your warranties, certificates, or contracts\nare about to expire, you'll see alerts here.` | Empty state message |
| `Load More` | Button |

**InboxPage.xaml.cs**
| String | Context |
|--------|---------|
| `Today` | Section header |
| `Yesterday` | Section header |
| `Last 7 Days` | Section header |
| `Last 30 Days` | Section header |
| `Last 3 Months` | Section header |
| `Older` | Section header |
| `Mark as Unread` | Action sheet option |
| `Delete` | Alert title / button |
| `Delete this notification?` | Alert message |
| `Yes` | Alert button |
| `No` | Alert button |
| `Error` | Alert title |
| `An error occurred. Please try again.` | Alert message |
| `All Caught Up` | Alert title |
| `You have no unread notifications.` | Alert message |
| `Mark All as Read` | Alert title |
| `Mark all {N} notifications as read?` | Alert message (dynamic) |

---

## 6. Add Document Pages

### AddWarrantyPage.xaml
| String | Context |
|--------|---------|
| `Create Warranty` | Page title |
| `Fill in your warranty details` | Subtitle |
| `Basic Information` | Section |
| `Title *` | Label |
| `Enter item name` | Placeholder |
| `Product Name *` | Label |
| `Enter product name` | Placeholder |
| `Serial Number (Optional)` | Label |
| `Enter serial number if available` | Placeholder |
| `Category *` | Label |
| `Electronics` | Picker item |
| `Appliances` | Picker item |
| `Fashion` | Picker item |
| `Health` | Picker item |
| `Home` | Picker item |
| `Sports` | Picker item |
| `Other` | Picker item |
| `Store / Retailer (Optional)` | Label |

### AddInvoicePage.xaml
| String | Context |
|--------|---------|
| `Create Invoice` | Page title |
| `Fill in your invoice details` | Subtitle |
| `Basic Information` | Section |
| `Title *` | Label |
| `Enter invoice title` | Placeholder |
| `Invoice Number *` | Label |
| `e.g. INV-2024-001` | Placeholder |
| `Status` | Label |
| `Select status` | Picker title |
| `Draft` | Picker item |
| `Sent` | Picker item |
| `Paid` | Picker item |
| `Overdue` | Picker item |
| `Cancelled` | Picker item |
| `Payment Method` | Label |
| `Select method` | Picker title |
| `Bank Transfer` | Picker item |
| `Credit Card` | Picker item |
| `Cash` | Picker item |
| `Cheque` | Picker item |
| `PayPal` | Picker item |
| `Other` | Picker item |
| `Parties` | Section |
| `Supplier / Vendor *` | Label |
| `Supplier or vendor name` | Placeholder |
| `Customer / Client *` | Label |
| `Customer or client name` | Placeholder |

### AddContractPage.xaml
| String | Context |
|--------|---------|
| `Create Contract` | Page title |
| `Fill in your contract details` | Subtitle |
| `Basic Information` | Section |
| `Title *` | Label |
| `Enter contract title` | Placeholder |
| `Contract Number *` | Label |
| `e.g. CONT-2024-001` | Placeholder |
| `Contract Type *` | Label |
| `Select type` | Picker title |
| `Service Agreement` | Picker item |
| `Employment` | Picker item |
| `Lease` | Picker item |
| `Purchase` | Picker item |
| `NDA` | Picker item |
| `Partnership` | Picker item |
| `Maintenance` | Picker item |
| `Other` | Picker item |
| `Status` | Label |
| `Active` | Picker item |
| `Draft` | Picker item |
| `Pending` | Picker item |
| `Expired` | Picker item |
| `Terminated` | Picker item |
| `Parties & Value` | Section |
| `Party A *` | Label |
| `First party name` | Placeholder |
| `Party B *` | Label |
| `Second party name` | Placeholder |

### AddCertificatePage.xaml
| String | Context |
|--------|---------|
| `Create Certificate` | Page title |
| `Fill in your certificate details` | Subtitle |
| `Basic Information` | Section |
| `Title *` | Label |
| `Enter certificate title` | Placeholder |
| `Certificate Number *` | Label |
| `e.g. CERT-2024-001` | Placeholder |
| `Certificate Type *` | Label |
| `Select type` | Picker title |
| `ISO` | Picker item |
| `Quality` | Picker item |
| `Safety` | Picker item |
| `Environmental` | Picker item |
| `Professional` | Picker item |
| `Academic` | Picker item |
| `Product` | Picker item |
| `Other` | Picker item |
| `Status` | Label |
| `Active` | Picker item |
| `Expired` | Picker item |
| `Pending` | Picker item |
| `Revoked` | Picker item |
| `Suspended` | Picker item |
| `Authority & Scope` | Section |
| `Holder Name *` | Label |
| `Name of certificate holder` | Placeholder |
| `Issuing Authority *` | Label |
| `Organization that issued the certificate` | Placeholder |

### AddSimpleFilePage.xaml
| String | Context |
|--------|---------|
| `Add File` | Page title |
| `Organise your documents` | Subtitle |
| `Basic Information` | Section |
| `Title *` | Label |
| `Enter file title` | Placeholder |
| `Category` | Label |
| `Select category` | Picker title |
| `Document` | Picker item |
| `Report` | Picker item |
| `Contract` | Picker item |
| `Receipt` | Picker item |
| `Manual` | Picker item |
| `Photo` | Picker item |
| `Spreadsheet` | Picker item |
| `Other` | Picker item |
| `File Date` | Label |
| `Tags` | Label |
| `e.g. important, 2024, finance` | Placeholder |
| `Description` | Label |
| `Add notes or description...` | Placeholder |
| `Attachments` | Section |
| `Photos and documents for this file` | Subtitle |

### AddTemplatedDocumentPage.xaml
| String | Context |
|--------|---------|
| `New Custom Document` | Page title |
| `Fill in the template fields below` | Subtitle |
| `Document Title *` | Label |

### Add Pages C# — Shared Strings (all Add pages)
| String | Context |
|--------|---------|
| `Unsaved Changes` | Alert title |
| `You have unsaved changes. Discard them?` | Alert message |
| `Discard` | Alert button |
| `Keep Editing` | Alert button |
| `Not Supported` | Alert title |
| `Camera capture is not supported on this device.` | Alert message |
| `Camera is not supported on this device.` | Alert message (variant) |
| `Error` | Alert title |
| `Unable to take photo: {message}` | Alert message (dynamic) |
| `Unable to pick photo: {message}` | Alert message (dynamic) |
| `Unable to process image: {message}` | Alert message (dynamic) |
| `Unable to remove image: {message}` | Alert message (dynamic) |
| `Unable to pick document: {message}` | Alert message (dynamic) |
| `Unable to remove document: {message}` | Alert message (dynamic) |
| `Upload Error` | Alert title |
| `Failed to upload image: {message}` | Alert message (dynamic) |
| `Failed to upload file: {message}` | Alert message (dynamic) |
| `Authentication Required` | Alert title |
| `Please sign in to upload images.` | Alert message |
| `OK` | Alert button (universal) |

### AddWarrantyPage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Validation` | Alert title |
| `Please enter valid data. Title, Product Name, Category, and Warranty Length are required.` | Alert message |
| `You must be logged in to add a warranty.` | Alert message |
| `Failed to save warranty. Please try again.` | Alert message |
| `An error occurred while saving the warranty: {message}` | Alert message (dynamic) |

### AddCertificatePage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Validation` | Alert title |
| `Please fill in all required fields (Title, Certificate Type, Issuing Authority).` | Alert message |
| `Expiration Date must be after Issue Date.` | Alert message |
| `You must be logged in to add a certificate.` | Alert message |
| `Failed to save certificate. Please try again.` | Alert message |
| `An error occurred while saving the certificate: {message}` | Alert message (dynamic) |

### AddContractPage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Validation` | Alert title |
| `Please fill in all required fields (Title, Contract Type).` | Alert message |
| `End Date must be after Start Date.` | Alert message |
| `You must be logged in to add a contract.` | Alert message |
| `Failed to save contract. Please try again.` | Alert message |
| `An error occurred while saving the contract: {message}` | Alert message (dynamic) |

### AddInvoicePage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Validation` | Alert title |
| `Please fill in all required fields with valid data (Title, Supplier Name, Total Amount).` | Alert message |
| `Due Date must be after Issue Date.` | Alert message |
| `You must be logged in to add an invoice.` | Alert message |
| `Failed to save invoice. Please try again.` | Alert message |
| `An error occurred while saving the invoice: {message}` | Alert message (dynamic) |

### AddSimpleFilePage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Validation` | Alert title |
| `Please enter a title.` | Alert message |
| `Please attach at least one file. This is a file document!` | Alert message |
| `You must be logged in to add a file document.` | Alert message |
| `Failed to save file document. Please try again.` | Alert message |
| `An error occurred while saving the file document: {message}` | Alert message (dynamic) |

### AddTemplatedDocumentPage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Validation` | Alert title |
| `Please enter a document title.` | Alert message |
| `Please fill in all required fields.` | Alert message |
| `You must be logged in.` | Alert message |
| `Failed to save document. Please try again.` | Alert message |
| `An error occurred: {message}` | Alert message (dynamic) |
| `Unable to pick image: {message}` | Alert message (dynamic) |
| `Unable to capture image: {message}` | Alert message (dynamic) |

---

## 7. Edit Pages (C# code-behind)

### Shared across all Edit pages
| String | Context |
|--------|---------|
| `Unsaved Changes` | Alert title |
| `You have unsaved changes. Discard them?` | Alert message |
| `Discard` | Alert button |
| `Keep Editing` | Alert button |
| `Camera not supported` | Toast message |
| `Not Supported` | Toast title |
| `Unable to take photo: {message}` | Toast message (dynamic) |
| `Unable to pick photo: {message}` | Toast message (dynamic) |
| `Unable to process image: {message}` | Toast message (dynamic) |
| `Unable to remove image: {message}` | Toast message (dynamic) |
| `Unable to pick document: {message}` | Toast message (dynamic) |
| `Unable to upload document: {message}` | Toast message (dynamic) |
| `Unable to remove document: {message}` | Toast message (dynamic) |
| `You must be logged in` | Toast message |
| `Authentication Required` | Toast title |
| `An error occurred: {message}` | Toast message (dynamic) |

### EditWarrantyPage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Please fill in all required fields` | Toast message |
| `Validation` | Toast title |
| `Please enter a valid warranty length` | Toast message |
| `Failed to update warranty` | Toast message |
| `Warranty updated successfully!` | Toast message |

### EditCertificatePage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Please fill in all required fields` | Toast message |
| `Validation` | Toast title |
| `Expiration Date must be after Issue Date` | Toast message |
| `Failed to update certificate` | Toast message |
| `Certificate updated successfully!` | Toast message |

### EditContractPage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Please fill in all required fields` | Toast message |
| `Validation` | Toast title |
| `End Date must be after Start Date` | Toast message |
| `Failed to update contract` | Toast message |
| `Contract updated successfully!` | Toast message |

### EditInvoicePage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Please fill in all required fields` | Toast message |
| `Validation` | Toast title |
| `Due Date must be after Issue Date` | Toast message |
| `Failed to update invoice` | Toast message |
| `Invoice updated successfully!` | Toast message |

### EditSimpleFilePage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Please enter a title` | Toast message |
| `Validation` | Toast title |
| `Failed to update file` | Toast message |
| `File updated successfully!` | Toast message |

### EditTemplatedDocumentPage.xaml.cs — Specific
| String | Context |
|--------|---------|
| `Validation` | Alert title |
| `Please enter a document title.` | Alert message |
| `You must be logged in.` | Alert message |
| `Failed to save changes. Please try again.` | Alert message |
| `An error occurred: {message}` | Alert message (dynamic) |
| `Not Supported` | Alert title |
| `Camera is not supported on this device.` | Alert message |
| `Unable to pick image: {message}` | Alert message (dynamic) |
| `Unable to capture image: {message}` | Alert message (dynamic) |
| `Upload Error` | Alert title |
| `Failed to upload image: {message}` | Alert message (dynamic) |
| `Failed to upload file: {message}` | Alert message (dynamic) |

---

## 8. Shared Dialogs & Pages

### UnsavedChangesDialog.xaml
| String | Context |
|--------|---------|
| `Unsaved Changes` | Dialog title |
| `You have unsaved changes` | Dialog message |
| `Would you like to save before leaving?` | Dialog message |
| `Cancel` | Button |
| `Discard` | Button |
| `Save` | Button |

### SignOutConfirmDialog.xaml
| String | Context |
|--------|---------|
| `Confirm Sign Out` | Dialog title |
| `Sign Out` | Button |
| `Cancel` | Button |

### StorageLimitSheet.xaml
| String | Context |
|--------|---------|
| `Storage Limit Reached` | Dialog title |
| `You have reached your free storage limit.\n\nUpgrade to Premium for unlimited storage and all other premium features.` | Dialog message |
| `Upgrade to Premium` | Button |
| `Not Now` | Button |

### ReauthRequiredDialog.xaml
| String | Context |
|--------|---------|
| `Session Expired` | Dialog title |
| `Your session has expired. Please sign in again to continue accessing your documents securely.` | Dialog message |
| `Sign In Again` | Button |

### DocumentDetailModal.xaml
| String | Context |
|--------|---------|
| `DETAILS` | Section header |
| `STATUS` | Label |
| `EXPIRATION` | Label |
| `DOCUMENT SUMMARY` | Section header |
| `📎 DOCUMENT ATTACHMENTS` | Section header |

### DocumentDetailModal.xaml.cs
| String | Context |
|--------|---------|
| `Saved to {fileName}` | Toast message (dynamic) |
| `File ready to save: {fileName}` | Toast message (dynamic) |
| `File ready: {fileName}` | Toast message (dynamic) |
| `Failed to download document. Please try again.` | Toast message |
| `Image saved to {fileName}` | Toast message (dynamic) |
| `Image ready to save: {fileName}` | Toast message (dynamic) |
| `Image ready: {fileName}` | Toast message (dynamic) |
| `Failed to download image. Please try again.` | Toast message |
| `Storage permission is required to download images.` | Toast message |
| `Storage permission is required to download files.` | Toast message |
| `Image downloaded to Downloads/{fileName}` | Toast message (dynamic) |
| `Downloaded to Downloads/{fileName}` | Toast message (dynamic) |
| `Failed to save image.` | Toast message |
| `Failed to save file.` | Toast message |
| `Failed to open image in fullscreen.` | Alert message |

### DocumentTypeSelectionPage.xaml
| String | Context |
|--------|---------|
| `Add Document` | Page title |
| `Choose Document Type` | Header |
| `Select the type of document you'd like to add` | Subtitle |
| `Warranty` | Option |
| `Product warranties and guarantees` | Description |
| `Contract` | Option |
| `Legal agreements and contracts` | Description |
| `Invoice` | Option |
| `Bills and payment documents` | Description |
| `Certificate` | Option |
| `Certifications and qualifications` | Description |
| `Cancel` | Button |

### DocumentTypeSelectionPage.xaml.cs
| String | Context |
|--------|---------|
| `Error` | Alert title |
| `Failed to add warranty. Please try again.` | Alert message |
| `Failed to add contract. Please try again.` | Alert message |
| `Failed to add invoice. Please try again.` | Alert message |
| `Failed to add certificate. Please try again.` | Alert message |

### AddDocumentModal.xaml
| String | Context |
|--------|---------|
| `Add New Document` | Modal title |
| `Choose a document type to add` | Subtitle |
| `Warranty` | Option |
| `Product guarantees` | Description |
| `Contract` | Option |
| `Legal agreements` | Description |
| `Invoice` | Option |
| `Payment records` | Description |
| `Certificate` | Option |
| `Certifications` | Description |
| `File` | Option |
| `Image, PDF, etc.` | Description |
| `Custom` | Option |
| `Your own template` | Description |
| `PRO` | Badge |

### ScanResultPage.xaml
| String | Context |
|--------|---------|
| `Scanning Document` | Title |
| `Analyzing your document with AI...` | Subtitle |
| `Scanning document...` | Loading text |
| `Document Type` | Label |
| `Extracted Text` | Label |
| `Failed to scan document.` | Error text |
| `Cancel` | Button |
| `Save as Document` | Button |

### ScanResultPage.xaml.cs
| String | Context |
|--------|---------|
| `Error` | Alert title |
| `Failed to upload the scanned image.` | Alert message |
| `You must be logged in to save documents.` | Alert message |
| `Success` | Alert title |
| `Scanned document saved successfully!` | Alert message |
| `Failed to save the scanned document. Please try again.` | Alert message |
| `Unable to save document: {message}` | Alert message (dynamic) |

### FilterOptionsPage.xaml
| String | Context |
|--------|---------|
| `Advanced Filters` | Page title |
| `Refine your document view` | Subtitle |
| `Document Type` | Section |
| `Reset` | Button |
| `Warranties` | Filter chip |
| `Contracts` | Filter chip |
| `Invoices` | Filter chip |
| `Certificates` | Filter chip |
| `Templates` | Filter chip |
| `Other` | Filter chip |
| `Status` | Section |
| `Active` | Filter chip |
| `Expiring` | Filter chip |
| `Expired` | Filter chip |
| `Category` | Section |
| `Sort By` | Section |
| `Date Range` | Section |
| `This Week` | Quick date |
| `This Month` | Quick date |
| `This Year` | Quick date |
| `Custom` | Quick date |
| `FROM` | Date label |
| `TO` | Date label |
| `Apply Filters` | Button |
| `Clear All` | Button |

### FilterOptionsPage.xaml.cs
| String | Context |
|--------|---------|
| `Invalid Date Range` | Alert title |
| `The start date cannot be later than the end date.` | Alert message |

---

## 9. Profile / Settings Pages

### ProfileMenuPage.xaml
| String | Context |
|--------|---------|
| `Free Plan` | Plan label |
| `⭐ Premium Member` | Plan label |
| `Upgrade to Premium` | Button |
| `Unlock all features` | Subtitle |
| `AI Scanning` | Feature |
| `Template Library Access` | Feature |
| `Unlimited Cloud Storage` | Feature |
| `Ad-Free Experience` | Feature |
| `Priority Support` | Feature |
| `Upgrade Now` | Button |
| `Submit a Support Ticket` | Title |
| `Describe a bug, feature request, or feedback...` | Placeholder |
| `Submit Ticket` | Button |
| `Settings` | Section |
| `Membership` | Menu item |
| `Manage your premium subscription` | Description |
| `Notifications` | Menu item |
| `Manage alerts and reminders` | Description |
| `Storage and Data` | Menu item |
| `Manage app data and cache` | Description |
| `Help and Support` | Section |
| `🧪 Subscription Test Panel` | Menu item (dev) |
| `Grant/remove PRO for testing (Dev only)` | Description (dev) |
| `Help Center` | Menu item |
| `FAQs, guides, and tutorials` | Description |
| `About Warrancy` | Menu item |
| `Version, terms, and information` | Description |
| `Sign Out` | Button |
| `Warrancy` | Brand |

### ProfileMenuPage.xaml.cs
| String | Context |
|--------|---------|
| `Error` | Alert title |
| `User information not loaded. Please refresh the page and try again.` | Alert message |
| `An error occurred while editing profile.` | Alert message |
| `User information not loaded. Please try again.` | Alert message |
| `Success` | Alert title |
| `Your display name has been updated successfully!` | Alert message |
| `Failed to update your name. Please try again.` | Alert message |
| `An error occurred: {message}` | Alert message (dynamic) |
| `Delete Account Permanently` | Alert title |
| `This will delete:\n- All your warranties\n- All your certificates\n- All your invoices\n- All your contracts\n- All uploaded images\n- Your account from the backend\n- Your sign-in data\n\nWARNING: THIS CANNOT BE UNDONE!\n\nAre you absolutely sure?` | Alert message (partial — has dynamic name/email) |
| `Continue` | Alert button |
| `Cancel` | Alert button |
| `Final Confirmation` | Prompt title |
| `To confirm account deletion, please type:\nDELETE\n\nThis is your last chance to cancel.` | Prompt message |
| `Confirm` | Prompt button |
| `Type DELETE` | Prompt placeholder |
| `DELETE` | Expected input |
| `Cancelled` | Alert title |
| `Account deletion cancelled. No changes were made.` | Alert message |
| `Account Deleted` | Alert title |
| `Your account has been permanently deleted.\n\nAll documents deleted\nAccount removed from backend\nSign-in data cleared\n\nThank you for using Warrancy.` | Alert message |
| `Failed to delete account. Error: {message}` | Alert message (dynamic) |
| `Subscription Management` | Action sheet title |
| `View Plan Details` | Action sheet option |
| `Upgrade/Downgrade (Coming Soon)` | Action sheet option |
| `Billing History (Coming Soon)` | Action sheet option |
| `Cancel Subscription (Coming Soon)` | Action sheet option |
| `Upgrade/Downgrade` | Alert title |
| `Plan management coming soon!` | Alert message (long — see source) |
| `Billing History` | Alert title |
| `Billing history coming soon!` | Alert message (long — see source) |
| `Cancel Subscription` | Alert title |
| `Subscription cancellation coming soon!` | Alert message (long — see source) |
| `An error occurred.` | Alert message |
| `Plan Details` | Alert title |
| `Premium Plan` | Plan info heading |
| `Free Plan` | Plan info heading |
| (Full plan detail texts — see ShowPlanDetails method in source) | |
| `Could not open notification preferences.` | Alert message |
| `Language & Region` | Alert title |
| `Language settings coming soon!` | Alert message (long — see source) |
| `Could not open storage settings.` | Alert message |
| `Could not open Subscription Test Panel.` | Alert message |
| `Help Center` | Alert title |
| `Help center coming soon!` | Alert message (long — see source) |
| `Empty Message` | Alert title |
| `Please write something before submitting.` | Alert message |
| `Please Wait` | Alert title |
| `You already submitted a ticket recently.\nYou can send another in {waitMsg}.` | Alert message (dynamic) |
| `Ticket Submitted` | Alert title |
| `Your mail app has been opened with your message pre-filled. Just hit Send!` | Alert message |
| `No Mail App Found` | Alert title |
| `You can reach us directly at:\n\n{email}` | Alert message (dynamic) |
| `Oops` | Alert title |
| `Something went wrong. Please try again or email us directly.` | Alert message |
| `About Warrancy` | Alert title |
| `Warrancy v{version}\n\nModern Document Management\nBuilt with .NET MAUI\nPowered by Azure Cloud\n\n© 2024 Warrancy Team\n\nTerms of Service\nPrivacy Policy\nOpen Source Licenses` | Alert message (dynamic) |
| `Sign Out` | Alert title / button |
| `Are you sure you want to sign out?` | Alert message |

### NotificationPreferencesPage.xaml
| String | Context |
|--------|---------|
| `Notification Preferences` | Page title |
| `Loading preferences...` | Loading text |
| `Expiration Alerts` | Section |
| `Warranty Expiring` | Toggle label |
| `Alert when warranties are about to expire` | Description |
| `Remind at:` | Label |
| `30d` | Chip |
| `14d` | Chip |
| `7d` | Chip |
| `1d` | Chip |
| `Certificate Expiring` | Toggle label |
| `Alert when certificates are about to expire` | Description |
| `Contract Ending` | Toggle label |
| `Alert when contracts are about to end` | Description |
| `Invoice Due Date` | Toggle label |
| `Alert when invoices are approaching due date` | Description |
| `Other Notifications` | Section |
| `Document Uploaded` | Toggle label |
| `Confirmation when documents are saved` | Description |
| `Subscription Expiring` | Toggle label |
| `Alert before your premium plan expires` | Description |
| `System Announcements` | Toggle label |
| `New features and important updates` | Description |

### NotificationPreferencesPage.xaml.cs
| String | Context |
|--------|---------|
| `Saved` | Alert title |
| `Your notification preferences have been updated.` | Alert message |
| `Error` | Alert title |
| `Failed to save preferences. Please try again.` | Alert message |
| `An error occurred while saving.` | Alert message |
| `Unsaved Changes` | Alert title |
| (discard prompt) | |

### StorageDataPage.xaml
| String | Context |
|--------|---------|
| `Storage & Data` | Page title |
| `Cloud Storage` | Section |
| `Documents Uploaded` | Label |
| `Actions` | Section |
| `Export Documents` | Button |
| `Download all your data as a ZIP file` | Description |
| `Clear Cache` | Button |
| `Calculating...` | Loading text |
| `Exporting documents...` | Loading text |

### StorageDataPage.xaml.cs
| String | Context |
|--------|---------|
| `Clear Cache` | Alert title |
| `This will remove all cached images and temporary files. Your documents are safe.` | Alert message |
| `Clear` | Alert button |
| `Cancel` | Alert button |
| `Done` | Alert title |
| `Cache cleared successfully.` | Alert message |
| `Error` | Alert title |
| `Could not clear cache. Please try again.` | Alert message |
| `Export Documents` | Alert title |
| `This will create a ZIP file containing all your document data in JSON format.\n\nYou can then share or save the file.` | Alert message |
| `Export` | Alert button |
| `Failed to export documents. Please try again.` | Alert message |

### AboutUsPage.xaml
| String | Context |
|--------|---------|
| `About Us` | Page title |
| `Learn more about our company and app` | Subtitle |
| `Warrancy` | Brand |
| `Version 1.0 (Snapshot)` | Version |
| `Developed by ne i martin kimov` | Credits |
| `Track, manage and categorize all your product warranties in one place.` | Description |
| `Company Information` | Section |
| `Detailed company information, mission statement, and contact details will be available here soon.` | Placeholder text |

### HelpPage.xaml
| String | Context |
|--------|---------|
| `Help & Support` | Page title |
| `Frequently asked questions and support` | Subtitle |
| `Help Center` | Section |
| `FAQs, tutorials, and support resources will be available here soon.` | Placeholder text |

### AppearancePage.xaml
| String | Context |
|--------|---------|
| `Appearance Settings` | Page title |
| `Customize the app's look and feel` | Subtitle |
| `Theme` | Section |
| `Select theme` | Label |
| `System Default` | Option |
| `Light` | Option |
| `Dark` | Option |
| `Language` | Section |
| `Select language` | Label |
| `English` | Option |
| `Bulgarian` | Option |
| `German` | Option |
| `French` | Option |
| `Spanish` | Option |
| `Text Size` | Section |
| `Medium` | Option |
| `Small` | Option |
| `Large` | Option |

### PremiumComparisonPage.xaml
| String | Context |
|--------|---------|
| `Go Beyond Limits` | Heading |
| `Free` | Tier name |
| `Premium` | Tier name |
| `per month` | Price suffix |
| `0.00€/year` | Annual price |
| `or 38.99€/year (save 18%)` | Annual price |
| `Feature` | Table header |
| `Documents` | Feature row |
| `Unlimited` | Feature value |
| `Cloud Storage` | Feature row |
| `25 MB` | Feature value |
| `AI Scanning` | Feature row |
| `3 scans` | Feature value |
| `Templates` | Feature row |
| `Ad-Free` | Feature row |
| `Priority Support` | Feature row |
| `Upgrade to Premium — 3.99€/month` | Button |
| `Restore Purchase` | Link |
| `Terms` | Link |
| `Privacy` | Link |

### PremiumComparisonPage.xaml.cs
| String | Context |
|--------|---------|
| `Upgrade to Premium` | Alert title |
| `You are about to subscribe to Warrancy Premium for €3.99/month.\n\nThis is a recurring monthly charge. You can cancel anytime.` | Alert message |
| `Subscribe` | Alert button |
| `Cancel` | Alert button |
| `Thank You!` | Alert title |
| `Your premium subscription has been activated.\nEnjoy all the premium features!` | Alert message |
| `Restore Purchase` | Alert title |
| `Checking for previous purchases...\n\nNo previous purchases found.` | Alert message |

---

## 10. Template Pages

### TemplateListPage.xaml
| String | Context |
|--------|---------|
| `My Templates` | Page title |
| `Premium` | Badge |
| `Create and manage custom templates` | Subtitle |
| `fields` | Count suffix |
| `No templates yet` | Empty state |
| `Create your first custom template to get started` | Empty state subtitle |
| `Manage Template` | Sheet title |
| `Choose an action` | Sheet subtitle |
| `Edit Template` | Action |
| `Duplicate` | Action |
| `Create Document` | Action |
| `Delete` | Action |
| `Cancel` | Button |

### TemplateListPage.xaml.cs
| String | Context |
|--------|---------|
| `Error` | Alert title |
| `Failed to load templates. Please try again.` | Alert message |
| `Success` | Alert title |
| `Template '{name}' duplicated successfully!` | Alert message (dynamic) |
| `Failed to duplicate template: {message}` | Alert message (dynamic) |
| `Delete Template` | Alert title (inferred from confirm dialog) |
| `Template deleted successfully!` | Alert message |
| `Failed to delete template: {message}` | Alert message (dynamic) |

### TemplateBuilderPage.xaml
| String | Context |
|--------|---------|
| `Create Template` | Page title |
| `Define custom fields for your documents` | Subtitle |
| `Template Information` | Section |
| `Template Name *` | Label |
| `Description (Optional)` | Label |
| `Template Fields` | Section |
| `0 fields` | Counter |
| `Add Field` | Button |
| `No fields yet` | Empty state |
| `Add your first field to get started` | Empty state subtitle |
| `Cancel` | Button |
| `Save Template` | Button |

### TemplateBuilderPage.xaml.cs
| String | Context |
|--------|---------|
| `Error` | Alert title |
| `Failed to load template.` | Alert message |
| `Validation Error` | Alert title |
| `Please enter a template name.` | Alert message |
| `Please add at least one field.` | Alert message |
| `User not authenticated.` | Alert message |
| `Success` | Alert title |
| `Template updated successfully!` | Alert message |
| `Template created successfully!` | Alert message |
| `Failed to save template: {message}` | Alert message (dynamic) |

---

## 11. Services (C#)

### ToastService.cs
| String | Context |
|--------|---------|
| `Success` | Default toast title |
| `Error` | Default toast title |
| `Warning` | Default toast title |
| `Info` | Default toast title |

### PhotoPermissionHelper.cs
| String | Context |
|--------|---------|
| `Camera Access Denied` | Alert title |
| `You have denied camera access. Please allow it in Settings to take photos.` | Alert message |
| `Open Settings` | Alert button |
| `Cancel` | Alert button |
| `Photos Access Denied` | Alert title |
| `You have denied photo library access. Please allow it in Settings to upload images.` | Alert message |

---

## 12. Subscription Test Page (Dev Only)

### SubscriptionTestPage.xaml
| String | Context |
|--------|---------|
| `Subscription Test Panel` | Title |
| `For testing PRO features during development` | Subtitle |
| `Current Subscription Status` | Section |
| `Tier:` | Label |
| `Loading...` | Placeholder |
| `Status:` | Label |
| `Expires:` | Label |
| `Custom Templates:` | Label |
| `Document Limit:` | Label |
| `Refresh Status` | Button |
| `Test Actions` | Section |
| `These buttons modify your subscription status for testing purposes only.` | Description |
| `Grant PRO (1 Month)` | Button |
| `Remove Subscription (Free Tier)` | Button |
| `Go to Custom Templates` | Button |
| `Development Only` | Warning title |
| `These test buttons should be removed before production deployment...` | Warning text |

### SubscriptionTestPage.xaml.cs
| String | Context |
|--------|---------|
| `Error` | Alert title |
| `User not authenticated` | Alert message |
| `Failed to load subscription status: {message}` | Alert message (dynamic) |
| `Could not retrieve user information` | Alert message |
| `Failed to grant PRO subscription` | Alert message |
| `Failed to remove subscription` | Alert message |

---

## Summary Statistics

| Area | Approximate Unique Strings |
|------|---------------------------|
| Navigation / Tabs | 4 |
| Login / Auth | ~20 |
| Home Page | ~25 |
| All Items Page | ~25 |
| Inbox Page | ~20 |
| Add Pages (XAML) | ~85 |
| Add Pages (C#) | ~40 |
| Edit Pages (C#) | ~30 |
| Shared Dialogs | ~30 |
| Shared Pages (Detail, Filter, Scan, DocType) | ~50 |
| Profile / Settings | ~80 |
| Premium / Subscription | ~30 |
| Templates | ~25 |
| Services | ~10 |
| **TOTAL** | **~474 unique strings** |
