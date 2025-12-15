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
        private TempAssignmentOrder _tempAssignmentOrder = new TempAssignmentOrder();

        public HlslAstWriter(ShaderModel shader)
            : base(shader)
        {
        }

        protected void WriteAst(HlslAst ast)
        {
            _compiler = new NodeCompiler(_registers);
            _grouper = new NodeGrouper(_registers);
            _templateMatcher = new TemplateMatcher(_grouper);

            StatementFinalizer.Finalize(ast.Statements);
            WriteStatements(ast.Statements);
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
            else
            {
                throw new NotImplementedException();
            }
        }

        private void WriteAssignmentStatement(AssignmentStatement assignmentStatement)
        {
            var tempComponents = (IDictionary<HlslDecompiler.DirectXShaderModel.RegisterComponentKey, HlslTreeNode>) assignmentStatement.Outputs
                .Where(o => {
                    if (!o.Key.RegisterKey.IsTempRegister)
                    {
                        return false;
                    }
                    if (assignmentStatement.Inputs.TryGetValue(o.Key, out var inputNode) && o.Value == inputNode)
                    {
                        return false;
                    }
                    return true;
                })
                .ToDictionary(o => o.Key, o => o.Value);
            foreach (var temp in GroupAssignments(tempComponents))
            {
                string compiled = _compiler.Compile(temp);
                WriteLine(compiled);
            }

            Dictionary<RegisterKey, HlslTreeNode[]> outputs =
                GroupComponents(assignmentStatement.Outputs.Where(o => o.Key.RegisterKey.IsOutput));
            foreach (var rootGroup in outputs.OrderBy<KeyValuePair<RegisterKey, HlslTreeNode[]>, int>(o => o.Key.Number))
            {
                RegisterDeclaration outputRegister = _registers.RegisterDeclarations[rootGroup.Key];
                string compiled = _compiler.Compile(rootGroup.Value);
                WriteLine($"o.{outputRegister.Name} = {compiled};");
            }
        }

        private void WriteClipStatement(ClipStatement clip)
        {
            string compiled = _compiler.Compile(clip.Values.Select(Reduce));
            WriteLine($"clip({compiled});");
        }

        private void WriteLoopStatement(LoopStatement loop)
        {
            string variableName = "i";
            WriteLine($"for (int {variableName} = 0; {variableName} < {loop.RepeatCount}; {variableName}++) {{");
            indent += "\t";
            WriteStatements(loop.Body);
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
            WriteIfStatementTempVariables(ifStatement);

            string comparison = _compiler.Compile(ifStatement.Comparison.Select(Reduce));
            WriteLine($"if ({comparison}) {{");
            indent += "\t";
            WriteStatements(ifStatement.TrueBody);
            indent = indent.Substring(0, indent.Length - 1);
            if (ifStatement.FalseBody != null)
            {
                WriteLine("} else {");
                indent += "\t";
                WriteStatements(ifStatement.FalseBody);
                indent = indent.Substring(0, indent.Length - 1);
                WriteLine("}");
            }
        }

        private void WriteIfStatementTempVariables(IfStatement ifStatement)
        {
            var newAssignments = (IDictionary<HlslDecompiler.DirectXShaderModel.RegisterComponentKey, HlslTreeNode>) ifStatement.Outputs
                .Where(o => o.Value is TempVariableNode)
                .Where(o => !ifStatement.Inputs.ContainsKey(o.Key))
                .ToDictionary(o => o.Key, o => o.Value);
            if (newAssignments.Count > 0)
            {
                foreach (var group in GroupAssignments(newAssignments))
                {
                    // Compile variable with all components
                    _compiler.Compile(group);

                    var variable = group.First() as TempVariableNode;
                    string size = variable.VariableSize != 1 ? variable.VariableSize.ToString() : "";
                    WriteLine($"float{size} t{variable.DeclarationIndex};");
                }
            }
        }

        private void WriteReturnStatement(ReturnStatement returnStatement)
        {
            Dictionary<RegisterKey, HlslTreeNode[]> outputs =
                GroupComponents(returnStatement.Outputs.Where(o => o.Key.RegisterKey.IsOutput))
                    .ToDictionary(r => r.Key, r => r.Value.Select(n => Reduce(n)).ToArray());

            if (outputs.Count == 1)
            {
                var rootGroup = outputs.First();
                var outputRegister = _registers.RegisterDeclarations[rootGroup.Key];
                string compiled = _compiler.Compile(rootGroup.Value);
                WriteLine($"return {compiled};");
            }
            else
            {
                foreach (var rootGroup in outputs.OrderBy(t => t.Value, _tempAssignmentOrder).ThenBy(o => o.Key.Number))
                {
                    RegisterDeclaration outputRegister = _registers.RegisterDeclarations[rootGroup.Key];
                    string compiled = _compiler.Compile(rootGroup.Value);
                    WriteLine($"o.{outputRegister.Name} = {compiled};");
                }
            }
        }

        private HlslTreeNode Reduce(HlslTreeNode node)
        {
            node = _templateMatcher.Reduce(node);
            NodeFinalizer.Finalize(new List<HlslTreeNode> { node });
            return node;
        }

        private List<HlslTreeNode[]> GroupAssignments(IDictionary<HlslDecompiler.DirectXShaderModel.RegisterComponentKey, HlslTreeNode> outputs)
        {
            var nodeGrouper = new NodeGrouper(_registers);

            var groups = new List<HlslTreeNode[]>();
            foreach (var registerGroup in outputs
                .Where(o => o.Key.RegisterKey.IsTempRegister || o.Key.RegisterKey.IsOutput)
                .OrderBy(o => o.Key.ComponentIndex)
                .GroupBy(o => o.Key.RegisterKey)
                .Select(o => o.Select(c => Reduce(c.Value)).ToArray())
                .Order(_tempAssignmentOrder))
            {
                var registerNodes = registerGroup.ToList();
                _compiler.Compile(registerNodes);
                foreach (var componentGroup in nodeGrouper.GroupComponents(registerNodes)) {
                    groups.Add(componentGroup.ToArray());
                }
            }
            groups.Sort(_tempAssignmentOrder);
            return groups;
        }

        private static Dictionary<RegisterKey, HlslTreeNode[]> GroupComponents(IEnumerable<KeyValuePair<HlslDecompiler.DirectXShaderModel.RegisterComponentKey, HlslTreeNode>> outputsByComponent)
        {
            return outputsByComponent
                .GroupBy(o => o.Key.RegisterKey)
                .ToDictionary<IGrouping<RegisterKey, KeyValuePair<RegisterComponentKey, HlslTreeNode>>, RegisterKey, HlslTreeNode[]>(
                    o => o.Key,
                    o => o
                        .OrderBy(x => x.Key.ComponentIndex)
                        .Select(x => x.Value)
                        .ToArray());
        }

        protected override void WriteMethodBody()
        {
            WriteAst(_ast);
        }
    }
}
