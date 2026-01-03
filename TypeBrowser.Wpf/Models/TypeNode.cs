using System.Collections.Generic;

namespace TypeBrowser.Wpf.Models
{
    public sealed class TypeNode
    {
        public string Name { get; }
        public string DisplayName { get; set; }
        public string? FullName { get; set; } // set for types
        public bool IsType { get; set; }
        public List<TypeNode> Children { get; } = new();
        public TypeNode(string name, string? displayName = null)
        {
            Name = name;
            DisplayName = displayName ?? name;
        }
    }
}