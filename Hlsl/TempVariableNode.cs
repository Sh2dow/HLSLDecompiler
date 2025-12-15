using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl
{
    public class TempVariableNode : HlslTreeNode
    {
        public TempVariableNode(RegisterComponentKey registerComponentKey, int? variableSize = null)
        {
            RegisterComponentKey = registerComponentKey;
            VariableSize = variableSize;
        }

        public RegisterComponentKey RegisterComponentKey { get; }
        public int? VariableSize { get; }
        public int ComponentIndex => RegisterComponentKey.ComponentIndex;

        public int? DeclarationIndex { get; set; }

        public override string ToString()
        {
            int index = RegisterComponentKey.RegisterKey.Number;
            return $"t{index}.{"xyzw"[ComponentIndex]}";
        }
    }
}
