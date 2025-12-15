using System;

namespace HlslDecompiler.DirectXShaderModel
{
    public class ResourceDefinition
    {
        public int BindPoint { get; }
        public D3DShaderInputType ShaderInputType { get; }
        public int Dimension { get; }

        public ResourceDefinition(int bindPoint, D3DShaderInputType shaderInputType, int dimension)
        {
            BindPoint = bindPoint;
            ShaderInputType = shaderInputType;
            Dimension = dimension;
        }

        public int GetDimensionSize()
        {
            // Typical mapping: 1D=1, 2D=2, 3D=3, CUBE=3, etc.
            return Dimension;
        }
    }
}
