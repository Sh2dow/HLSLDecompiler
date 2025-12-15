using System.Collections.Generic;

namespace HlslDecompiler.Hlsl.FlowControl
{
    public class AssignmentStatement : IStatement
    {
        public AssignmentStatement(Dictionary<DirectXShaderModel.RegisterComponentKey, HlslTreeNode> outputs)
        {
            Outputs = outputs;
        }

        public Dictionary<DirectXShaderModel.RegisterComponentKey, HlslTreeNode> Outputs { get; }
        public Closure Closure => null; // Not used in this context
    }
}

