using System.Collections.Generic;
using System.Linq;
using HlslDecompiler.Operations;
using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.FlowControl
{
    public class NodeFinalizer
    {
        private IList<HlslTreeNode> _nodes;

        private NodeFinalizer(IList<HlslTreeNode> nodes)
        {
            _nodes = nodes;
        }

        public static void Finalize(IList<HlslTreeNode> statements)
        {
            var finalizer = new NodeFinalizer(statements);
            finalizer.FinalizeNodes();
        }

        private void FinalizeNodes()
        {
            AdjustNodeInputOrder();
        }

        private void AdjustNodeInputOrder()
        {
            new NodeVisitor(_nodes).Visit(node =>
            {
                if (node is DotProductOperation dot &&
                    dot.X.Inputs.All(x => !IsConstant(x)) &&
                    dot.Y.Inputs.All(y => IsConstant(y)))
                {
                    SwapInputs(dot);
                }
                else if (node is AddOperation add &&
                    IsConstant(add.Addend1) &&
                    !IsConstant(add.Addend2))
                {
                    SwapInputs(add);
                }
            });
        }

        private static bool IsConstant(HlslTreeNode node)
        {
            if (node is RegisterInputNode r)
            {
                var key = r.RegisterComponentKey.RegisterKey;
                if (key is D3D9RegisterKey d3d9)
                {
                    return d3d9.Type == RegisterType.Const ||
                           d3d9.Type == RegisterType.Const2 ||
                           d3d9.Type == RegisterType.Const3 ||
                           d3d9.Type == RegisterType.Const4 ||
                           d3d9.Type == RegisterType.ConstInt;
                }
                if (key is D3D10RegisterKey d3d10)
                {
                    return d3d10.OperandType == OperandType.ConstantBuffer;
                }
            }
            return false;
        }

        private static void SwapInputs(HlslTreeNode node)
        {
            var temp = node.Inputs[0];
            node.Inputs[0] = node.Inputs[1];
            node.Inputs[1] = temp;
        }
    }
}
