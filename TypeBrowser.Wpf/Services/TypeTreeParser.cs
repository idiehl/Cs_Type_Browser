using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TypeBrowser.Wpf.Models;

namespace TypeBrowser.Wpf.Services
{
    public static class TypeTreeParser
    {
        private static readonly char[] Dot = new[] { '.' };
        private static readonly char[] Plus = new[] { '+' };

        public static List<TypeNode> ParseFromFile(string path)
        {
            using var sr = new StreamReader(path, Encoding.UTF8, true);
            return Parse(sr);
        }

        public static List<TypeNode> Parse(TextReader reader)
        {
            var roots = new List<TypeNode>();
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                if (line.Length == 0) continue;

                // unescape PowerShell-style escaped symbols (\+ , \` , \_)
                line = line.Replace("\+", "+").Replace("\`", "`").Replace("\_", "_").Replace("\", "");

                AddLine(roots, line);
            }
            // sort children alphabetically for stable UI
            foreach (var r in roots) SortRecursive(r);
            return roots;
        }

        private static void SortRecursive(TypeNode n)
        {
            n.Children.Sort((a,b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
            foreach (var c in n.Children) SortRecursive(c);
        }

        private static void AddLine(List<TypeNode> roots, string fullName)
        {
            var current = roots;
            TypeNode? last = null;

            // split by namespace (.) first
            var nsParts = fullName.Split(Dot, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < nsParts.Length; i++)
            {
                var seg = nsParts[i];
                // if last segment contains nested types, split by '+'
                if (i == nsParts.Length - 1)
                {
                    var nested = seg.Split(Plus, StringSplitOptions.RemoveEmptyEntries);
                    for (int j = 0; j < nested.Length; j++)
                    {
                        var name = nested[j];
                        var display = name;
                        var node = current.FirstOrDefault(n => n.Name == name);
                        if (node == null)
                        {
                            node = new TypeNode(name, display);
                            current.Add(node);
                        }
                        last = node;
                        current = node.Children;
                    }
                }
                else
                {
                    var node = current.FirstOrDefault(n => n.Name == seg);
                    if (node == null)
                    {
                        node = new TypeNode(seg);
                        node.IsType = false; // namespace segment
                        current.Add(node);
                    }
                    last = node;
                    current = node.Children;
                }
            }
            if (last != null)
            {
                last.IsType = true;
                last.FullName = fullName;
            }
        }
    }
}