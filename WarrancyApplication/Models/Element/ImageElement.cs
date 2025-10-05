using System;

namespace WarrancyApplication.Models.Element
{
    public class ImageElement : DocumentElement
    {
        public required string ImageUrl { get; set; } // URL to blob storage
    }
}