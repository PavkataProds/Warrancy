using System;

namespace WarrancyApplication.Models.Element
{
    public class FileElement : DocumentElement
    {
        public required string FileName { get; set; }
        public required string FileUrl { get; set; }
    }
}