using System;
using System.Collections.Generic;
using WarrancyApplication.Models.Element;

namespace WarrancyApplication.Models
{
    public abstract class Document
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid OwnerId { get; set; }
        public required string Title { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public List<DocumentElement> Elements { get; set; } = new List<DocumentElement>();

        public void AddElement(DocumentElement element)
        {
            Elements.Add(element);
            UpdatedAt = DateTime.UtcNow;
        }

        public void RemoveElement(DocumentElement element)
        {
            Elements.Remove(element);
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
