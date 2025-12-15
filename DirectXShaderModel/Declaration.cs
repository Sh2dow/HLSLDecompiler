using System;

namespace HlslDecompiler.DirectXShaderModel
{
    public class ConstantDeclaration
    {
        public string Name { get; private set; }
        public RegisterSet RegisterSet { get; private set; }
        public short RegisterIndex { get; private set; }
        public short RegisterCount { get; private set; }
        public ParameterClass ParameterClass { get; private set; }
        public ParameterType ParameterType { get; private set; }
        public int Rows { get; private set; }
        public int Columns { get; private set; }
        public int Elements { get; private set; }

        public ConstantDeclaration(string name, RegisterSet registerSet, short registerIndex, short registerCount,
            ParameterClass parameterClass, ParameterType parameterType, int rows, int columns, int elements)
        {
            Name = name;
            RegisterSet = registerSet;
            RegisterIndex = registerIndex;
            RegisterCount = registerCount;
            ParameterClass = parameterClass;
            ParameterType = parameterType;
            Rows = rows;
            Columns = columns;
            Elements = elements;
        }

        public bool ContainsIndex(int index)
        {
            return (index >= RegisterIndex) && (index < RegisterIndex + RegisterCount);
        }

        public int GetSamplerDimension()
        {
            return ParameterType switch
            {
                ParameterType.Sampler1D => 1,
                ParameterType.Sampler2D => 2,
                ParameterType.Sampler3D or ParameterType.SamplerCube => 3,
                _ => throw new InvalidOperationException(),
            };
        }

        public override string ToString()
        {
            return Name;
        }
    }

    // https://docs.microsoft.com/en-us/windows-hardware/drivers/display/dcl-instruction
    public class RegisterDeclaration
    {
        public RegisterDeclaration(RegisterKey registerKey, string semantic, int writeMask, ResultModifier resultModifier)
        {
            RegisterKey = registerKey;
            Semantic = semantic;
            WriteMask = writeMask;
            ResultModifier = resultModifier;
        }

        public RegisterDeclaration(RegisterKey registerKey, string semantic, int writeMask)
            : this(registerKey, semantic, writeMask, ResultModifier.None)
        {
        }

        public RegisterKey RegisterKey { get; }
        public string Semantic { get; }
        public ResultModifier ResultModifier { get; }
        public string Name => Semantic.ToLower();
        public int WriteMask { get; set; }
        public int MaskedLength { get; set; }
        public string TypeName
        {
            get
            {
                string centroid = ResultModifier.HasFlag(ResultModifier.Centroid) ? "centroid " : "";
                string type = ResultModifier.HasFlag(ResultModifier.PartialPrecision) ? "half" : "float";
                string length = MaskedLength > 1 ? MaskedLength.ToString() : "";
                return centroid + type + length;
            }
        }

        public override string ToString()
        {
            return RegisterKey.ToString() + " " + Name;
        }
    }
}
