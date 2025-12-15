using System.Collections.Generic;

namespace HlslDecompiler.Hlsl
{
    public static class HlslTreeNodeExtensions
    {
        // Recursively checks if 'input' is an input (direct or indirect) of 'node'.
        public static bool IsInputOf(this HlslTreeNode input, HlslTreeNode node)
        {
            if (node == null || node.Inputs == null)
                return false;
            var visited = new HashSet<HlslTreeNode>();
            var stack = new Stack<HlslTreeNode>();
            stack.Push(node);
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (current == input)
                    return true;
                if (visited.Add(current) && current.Inputs != null)
                {
                    foreach (var child in current.Inputs)
                    {
                        stack.Push(child);
                    }
                }
            }
            return false;
        }
    }
}

