using System;

namespace WarrancyApplication.Models
{
    public abstract class DocumentElement
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public int Order { get; set; }
    }
}
