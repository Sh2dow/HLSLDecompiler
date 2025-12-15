using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl.FlowControl;
using HlslDecompiler.Hlsl.TemplateMatch;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl
{
    public class HlslAstWriter : HlslWriter
    {
        private NodeCompiler _compiler;
        private NodeGrouper _grouper;
        private TemplateMatcher _templateMatcher;

        public HlslAstWriter(ShaderModel shader)
            : base(shader)
        {
        }

        protected void WriteAst(HlslAst ast)
        {
            _compiler = new NodeCompiler(_registers);
            _grouper = new NodeGrouper(_registers);
            _templateMatcher = new TemplateMatcher(_grouper);

            // SM4 patch: finalize statements and write all
            // (if StatementFinalizer is not present, skip this step)
            // StatementFinalizer.Finalize(ast.Statements);
            WriteStatements(ast.Statement is StatementSequence seq ? seq.Statements : new List<IStatement> { ast.Statement });
        }

        private void WriteStatements(IList<IStatement> statements)
        {
            foreach (IStatement statement in statements)
            {
                WriteStatement(statement);
            }
        }

        private void WriteStatement(IStatement statement)
        {
            if (statement is AssignmentStatement assignmentStatement)
            {
                WriteAssignmentStatement(assignmentStatement);
            }
            else if (statement is ClipStatement clip)
            {
                WriteClipStatement(clip);
            }
            else if (statement is LoopStatement loop)
            {
                WriteLoopStatement(loop);
            }
            else if (statement is BreakStatement breakStatement)
            {
                WriteBreakStatement(breakStatement);
            }
            else if (statement is IfStatement ifStatement)
            {
                WriteIfStatement(ifStatement);
            }
            else if (statement is ReturnStatement returnStatement)
            {
                WriteReturnStatement(returnStatement);
            }
            else if (statement is StatementSequence sequence)
            {
                WriteStatements(sequence.Statements);
            }
            else
            {
                throw new NotImplementedException();
            }
        }

        private void WriteAssignmentStatement(AssignmentStatement assignmentStatement)
        {
            // Only outputs to temp registers
            var tempComponents = assignmentStatement.Outputs
                .Where(o => o.Key.RegisterKey.IsTempRegister)
                .ToDictionary(o => o.Key, o => o.Value);
            foreach (var temp in GroupAssignments(tempComponents))
            {
                string compiled = _compiler.Compile(temp);
                WriteLine(compiled);
            }

            // Outputs to output registers
            var outputs = GroupComponents(assignmentStatement.Outputs.Where(o => o.Key.RegisterKey.IsOutput))
                .ToDictionary(r => r.Key, r => Reduce(r.Value));
            foreach (var rootGroup in outputs.OrderBy(o => o.Key.Number))
            {
                var outputRegister = _registers.MethodOutputRegisters[rootGroup.Key];
                string compiled = _compiler.Compile(rootGroup.Value);
                WriteLine($"o.{outputRegister.Name} = {compiled};");
            }
        }

        private void WriteClipStatement(ClipStatement clip)
        {
            string compiled = _compiler.Compile(Reduce(clip.Value));
            WriteLine($"clip({compiled});");
        }

        private void WriteLoopStatement(LoopStatement loop)
        {
            string variableName = "i";
            WriteLine($"for (int {variableName} = 0; {variableName} < {loop.RepeatCount}; {variableName}++) {{");
            indent += "\t";
            WriteStatements(loop.Body.Statements);
            indent = indent.Substring(0, indent.Length - 1);
            WriteLine("}");
        }

        private void WriteBreakStatement(BreakStatement breakStatement)
        {
            bool? constantComparison = ConstantMatcher.TryEvaluateComparison(breakStatement.Comparison);
            if (constantComparison.HasValue && constantComparison.Value)
            {
                WriteLine("break;");
            }
        }

        private void WriteIfStatement(IfStatement ifStatement)
        {
            string comparison = _compiler.Compile(Reduce(ifStatement.Comparison));
            WriteLine($"if ({comparison}) {{");
            indent += "\t";
            WriteStatements(ifStatement.TrueBody.Statements);
            indent = indent.Substring(0, indent.Length - 1);
            if (ifStatement.FalseBody != null)
            {
                WriteLine("} else {");
                indent += "\t";
                WriteStatements(ifStatement.FalseBody.Statements);
                indent = indent.Substring(0, indent.Length - 1);
                WriteLine("}");
            }
        }

        private void WriteReturnStatement(ReturnStatement returnStatement)
        {
            var outputs = GroupComponents(returnStatement.Closure.Outputs.Where(o => o.Key.RegisterKey.IsOutput))
                .ToDictionary(r => r.Key, r => Reduce(r.Value));
            if (outputs.Count == 1)
            {
                var rootGroup = outputs.First();
                var outputRegister = _registers.MethodOutputRegisters[rootGroup.Key];
                string compiled = _compiler.Compile(rootGroup.Value);
                WriteLine($"return {compiled};");
            }
            else
            {
                foreach (var rootGroup in outputs.OrderBy(o => o.Key.Number))
                {
                    var outputRegister = _registers.MethodOutputRegisters[rootGroup.Key];
                    string compiled = _compiler.Compile(rootGroup.Value);
                    WriteLine($"o.{outputRegister.Name} = {compiled};");
                }
            }
        }

        private HlslTreeNode Reduce(HlslTreeNode node)
        {
            return _templateMatcher.Reduce(node);
        }

        private static Dictionary<RegisterKey, HlslTreeNode> GroupComponents(IEnumerable<KeyValuePair<RegisterComponentKey, HlslTreeNode>> outputsByComponent)
        {
            return outputsByComponent
                .OrderBy(o => o.Key.ComponentIndex)
                .GroupBy(o => o.Key.RegisterKey)
                .ToDictionary(
                    o => o.Key,
                    o => (HlslTreeNode)new GroupNode(o.Select(o => o.Value).ToArray()));
        }

        private static List<HlslTreeNode[]> GroupAssignments(Dictionary<RegisterComponentKey, HlslTreeNode> outputs)
        {
            return outputs
                .OrderBy(o => o.Key.ComponentIndex)
                .GroupBy(o => o.Key.RegisterKey)
                .Select(o => o.Select(c => c.Value).ToArray())
                .ToList();
        }

        protected override void WriteMethodBody()
        {
            WriteAst(_ast);
        }
    }
}
