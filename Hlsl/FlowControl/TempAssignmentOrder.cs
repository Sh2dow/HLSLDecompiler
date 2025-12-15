using System.Collections.Generic;
using System.Linq;
using HlslDecompiler.Hlsl;

namespace HlslDecompiler.Hlsl.FlowControl
{
    public class TempAssignmentOrder : IComparer<HlslTreeNode>, IComparer<HlslTreeNode[]>
    {
        public int Compare(HlslTreeNode[] x, HlslTreeNode[] y)
        {
            if (x.Any(i => y.Any(i2 => i.IsInputOf(i2))))
            {
                return -1;
            }
            if (y.Any(i => x.Any(i2 => i.IsInputOf(i2))))
            {
                return 1;
            }
            return 0;
        }

        public int Compare(HlslTreeNode x, HlslTreeNode y)
        {
            if (HlslTreeNodeExtensions.IsInputOf(x, y))
            {
                return -1;
            }
            if (HlslTreeNodeExtensions.IsInputOf(y, x))
            {
                return 1;
            }
            return 0;
        }
    }
}
