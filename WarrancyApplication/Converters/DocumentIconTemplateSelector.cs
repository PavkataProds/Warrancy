using Microsoft.Maui.Controls;

namespace WarrancyApplication.Converters
{
    /// <summary>
    /// DataTemplateSelector that returns the appropriate document icon template based on document type
    /// </summary>
    public class DocumentIconTemplateSelector : DataTemplateSelector
    {
        public DataTemplate? WarrantyIconTemplate { get; set; }
        public DataTemplate? ContractIconTemplate { get; set; }
        public DataTemplate? InvoiceIconTemplate { get; set; }
        public DataTemplate? CertificateIconTemplate { get; set; }
        public DataTemplate? DefaultIconTemplate { get; set; }

        protected override DataTemplate? OnSelectTemplate(object item, BindableObject container)
        {
            // Try to get DocumentType from the binding context
            if (container is BindableObject bindable && bindable.BindingContext != null)
            {
                var context = bindable.BindingContext;
                var docTypeProperty = context.GetType().GetProperty("DocumentType");
                
                if (docTypeProperty != null)
                {
                    var docType = docTypeProperty.GetValue(context) as string;
                    
                    return docType?.ToLower() switch
                    {
                        "warranty" => WarrantyIconTemplate,
                        "contract" => ContractIconTemplate,
                        "invoice" => InvoiceIconTemplate,
                        "certificate" => CertificateIconTemplate,
                        _ => DefaultIconTemplate
                    };
                }
            }
            
            // If we can't determine the type, check if item is a string
            if (item is string itemDocType)
            {
                return itemDocType.ToLower() switch
                {
                    "warranty" => WarrantyIconTemplate,
                    "contract" => ContractIconTemplate,
                    "invoice" => InvoiceIconTemplate,
                    "certificate" => CertificateIconTemplate,
                    _ => DefaultIconTemplate
                };
            }
            
            return DefaultIconTemplate;
        }
    }
}
