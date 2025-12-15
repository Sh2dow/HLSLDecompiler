using System.Collections.Generic;
using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.FlowControl
{
    public class StatementSequence : IStatement
    {
        public StatementSequence(Closure closure)
        {
            Closure = closure;
        }

        public List<IStatement> Statements { get; } = new List<IStatement>();
        public Closure Closure { get; }
        public IDictionary<RegisterComponentKey, HlslTreeNode> Inputs { get; } = new Dictionary<RegisterComponentKey, HlslTreeNode>();
        public IDictionary<RegisterComponentKey, HlslTreeNode> Outputs => Closure.Outputs;
    }
}
