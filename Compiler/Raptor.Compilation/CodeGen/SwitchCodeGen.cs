using Raptor.Compilation.Ast;
using Raptor.Compilation.Ast.Abstractions;
using Raptor.Compilation.BuildLogging;
using Raptor.Compilation.CodeGen.Abstractions;
using Raptor.Compilation.LlvmWrappers;
using Raptor.Compilation.LlvmWrappers.CLayer;
using Raptor.Compilation.Meta;
using Raptor.Compilation.Modules;
using Raptor.Compilation.Variables;

namespace Raptor.Compilation.CodeGen;

public class SwitchCodeGen : ICodeGen
{
    private readonly ICodeGen _switchOn;
    private readonly Dictionary<SwitchCase, SwitchBlockCodeGen> _sections;
    private readonly Dictionary<SwitchCase, SwitchCase> _fallThroughs;
    private readonly SwitchBlockCodeGen? _defaultBlock;

    private readonly TypeRef _switchOnType;

    private readonly BuildState _buildState;

    public SwitchCodeGen(
        ICodeGen switchOn,
        Dictionary<SwitchCase, SwitchBlockCodeGen> sections,
        Dictionary<SwitchCase, SwitchCase> fallThroughs,
        SwitchBlockCodeGen? defaultBlock,
        TypeRef switchOnType,
        BuildState buildState)
    {
        _switchOn = switchOn;
        _sections = sections;
        _fallThroughs = fallThroughs;
        _defaultBlock = defaultBlock;
        _switchOnType = switchOnType;
        _buildState = buildState;
    }

    public ValueRef CodeGen(CodeGenContext context)
    {
        context.Builder.EmitLocation(_buildState.Location, context.DebugScope);

        Function stackSave = context.ModuleRegistry.GetStackSave();
        Function stackRestore = context.ModuleRegistry.GetStackRestore();

        ValueRef saved = stackSave.Call(context.Builder, new ValueRef[0]);

        LlvmBasicBlockRef startBlock = context.Builder.GetInsertBlock();
        LlvmValueRef parent = startBlock.Parent;
        LlvmBasicBlockRef? continueBlock = !Branches(context.Primitives) ? parent.AppendBasicBlock("switchContinue") : null;
        LlvmBasicBlockRef defaultBlock = parent.AppendBasicBlock("switchDefault");

        var switchOnContext = context.CloneForNewScope(_buildState);

        ValueRef? switchOnV;
        ValueRef? address = null;
        Struct? s = null;
        if ((_switchOnType.DereferenceType() ?? _switchOnType).IsInt())
        {
            switchOnV = _switchOn.CodeGen(switchOnContext);
            if(_switchOnType.IsPointer())
            {
                switchOnV = switchOnV.Load(switchOnContext.Builder);
            }
        }
        else
        {
            s = context.ModuleContext.GetStruct(_switchOnType.DereferenceType() ?? _switchOnType);

            if (s == null)
            {
                throw new CompilerException("Invalid switch logic.");
            }

            address = _switchOnType.IsPointer()
                ? _switchOn.CodeGen(switchOnContext)
                : _switchOn.GetAddress(switchOnContext);

            switchOnV = address?
                .StructGep(context.Builder, 0, context.Primitives.I32)
                .Load(context.Builder);
        }

        if (switchOnV == null)
        {
            throw new CompilerException("Invalid switch on value was passed through to code generation.");
        }

        CodeGenDefaultBlock(
            switchOnContext,
            defaultBlock,
            continueBlock);

        context.Builder.PositionBuilderAtEnd(startBlock);
        ValueRef switchExpr = switchOnV.Switch(context.Builder, defaultBlock, (uint)_sections.Count);
        Dictionary<SwitchCase, LlvmBasicBlockRef> blocks = CodeGenBlocks(
            switchOnContext,
            parent,
            continueBlock,
            s,
            switchExpr,
            address);

        AddCases(s, switchExpr, blocks, context.LlvmInfo);

        if (continueBlock.HasValue)
        {
            context.Builder.PositionBuilderAtEnd(continueBlock.Value);
            context.Builder.EmitLocation(_buildState.Location, context.DebugScope);
            stackRestore.Call(context.Builder, [saved]);
        }

        return ValueRef.ConstBool(false, context.LlvmInfo);
    }

    private void CodeGenDefaultBlock(
        CodeGenContext context,
        LlvmBasicBlockRef defaultBlock,
        LlvmBasicBlockRef? continueBlock)
    {
        context.Builder.PositionBuilderAtEnd(defaultBlock);
        if (_defaultBlock != null)
        {
            CodeGenContext blockContext = context.CloneForNewScope(_buildState);

            _defaultBlock.CodeGen(blockContext);
            if (continueBlock.HasValue && !_defaultBlock.Branches(context.Primitives))
            {
                context.Builder.CreateBranch(continueBlock.Value);
            }
        }
        else
        {
            if (continueBlock.HasValue)
            {
                context.Builder.CreateBranch(continueBlock.Value);
            }
            else
            {
                if (context.ReturnType == null || context.ReturnType == context.Primitives.Void)
                {
                    context.Builder.CreateRetVoid();
                }
                else
                {
                    context.ReturnType
                        .Alloca(context.Builder, "defaultReturn")
                        .Load(context.Builder)
                        .Return(context.Builder);
                }
            }
        }
    }

    private Dictionary<SwitchCase, LlvmBasicBlockRef> CodeGenBlocks(
        CodeGenContext context,
        LlvmValueRef parent,
        LlvmBasicBlockRef? continueBlock,
        Struct? s,
        ValueRef switchExpr,
        ValueRef? switchOnAddress)
    {
        var blocks = new Dictionary<SwitchCase, LlvmBasicBlockRef>();
        foreach (KeyValuePair<SwitchCase, SwitchBlockCodeGen> pair in _sections)
        {
            LlvmBasicBlockRef sectionBlock = parent.AppendBasicBlock("switchMatch");
            context.Builder.PositionBuilderAtEnd(sectionBlock);

            CodeGenContext blockContext = context.CloneForNewScope(_buildState);

            int intVal = pair.Key switch
            {
                EnumCase enumCase => ExtractEnumCase(blockContext, enumCase, s, switchOnAddress),
                IntCase intCase => intCase.Value,
            };

            pair.Value.CodeGen(blockContext);

            if (!pair.Value.Branches(context.Primitives))
            {
                if (continueBlock == null)
                {
                    throw new CompilerException("Continue block wasn't set for switch");
                }

                context.Builder.CreateBranch(continueBlock.Value);
            }

            switchExpr.AddCase(ValueRef.ConstI32(intVal, context.LlvmInfo), sectionBlock);
            blocks.Add(pair.Key, sectionBlock);
        }

        return blocks;
    }

    private int ExtractEnumCase(
        CodeGenContext blockContext,
        EnumCase enumCase,
        Struct? s,
        ValueRef? switchOnAddress)
    {
        if (s == null)
        {
            throw new CompilerException("Enum struct was null.");
        }

        if (switchOnAddress == null)
        {
            throw new CompilerException("Switch on address was null for an enum.");
        }

        ExtractEnumCaseFields(blockContext, switchOnAddress, enumCase, s);
        return s.EnumItems[enumCase.Value].Value;
    }

    private void ExtractEnumCaseFields(
        CodeGenContext context,
        ValueRef address,
        EnumCase enumCase,
        Struct s)
    {
        if (enumCase.Extracts.Length == 0)
        {
            return;
        }

        Struct? variantType = context.ModuleContext.GetStruct(
            Struct.GetVariantTypeName(s.Name, enumCase.Value),
            null,
            _buildState,
            context.GenericLookup.SourcePackage);

        if (variantType == null)
        {
            return;
        }

        ValueRef dataField = address
            .StructGep(context.Builder, 1, s.Fields[1].Type)
            .PointerCast(context.Builder, variantType.Type.PointerType(), "dataFieldCast", context.LlvmInfo);

        string[] extracts = enumCase.Extracts;
        for (uint i = 0; i < variantType.Fields.Length; i++)
        {
            StructField field = variantType.Fields[i];

            TypeRef type = _switchOnType.IsPointer() ? field.Type.PointerType() : field.Type;

            context.Scope.AddVariable(extracts[i], _buildState);

            ValueRef extractGep = dataField.StructGep(context.Builder, i, type);
            var variableExpr = new VariableDeclarationCodeGen(
                extracts[i],
                type,
                _buildState);

            ValueRef? varAddress = variableExpr.GetAddress(context);
            if (varAddress == null)
            {
                throw new CompilerException("Variable address null after code generation for case extractions");
            }
            varAddress.Store(context.Builder, _switchOnType.IsPointer() ? extractGep : extractGep.Load(context.Builder));
        }
    }

    private void AddCases(Struct? s, ValueRef switchExpr, Dictionary<SwitchCase, LlvmBasicBlockRef> blocks, LlvmInfo llvmInfo)
    {
        foreach (KeyValuePair<SwitchCase, SwitchCase> pair in _fallThroughs)
        {
            int val = pair.Key switch
            {
                IntCase intCase => intCase.Value,
                EnumCase enumCase => (s ?? throw new CompilerException("Class was not set for enum while adding cases."))
                    .EnumItems[enumCase.Value].Value,
            };

            switchExpr.AddCase(ValueRef.ConstI32(val, llvmInfo), blocks[pair.Value]);
        }
    }

    public ValueRef? GetAddress(CodeGenContext context) => null;

    public TypeRef Type(AnalysisContext context) => context.Primitives.Void;

    public VariableInfo? GetVarInfo(AnalysisContext context) => null;

    public CompTimeValue? AsCompTimeValue(AnalysisContext analysisContext) => null;

    public bool Returns(Primitives primitives)
    {
        return _sections.Values.All(x => x.Returns(primitives)) && (_defaultBlock == null || _defaultBlock.Returns(primitives));
    }

    public bool Branches(Primitives primitives)
    {
        return _sections.Values.All(x => x.Branches(primitives)) && (_defaultBlock == null || _defaultBlock.Branches(primitives));
    }

    public bool IsAddressable() => false;

    public unsafe TypedExpression* AsTypedExpression(AnalysisContext context, MetaAllocator allocator, LlvmInfo llvmInfo)
    {
        TypedSwitchBlock** casesPtr = (TypedSwitchBlock**)allocator.Alloc<IntPtr>(_sections.Count);
        int i = 0;
        foreach (KeyValuePair<SwitchCase, SwitchBlockCodeGen> pair in _sections)
        {
            TypedSwitchBlock* block = allocator.Alloc<TypedSwitchBlock>();
            *block = new TypedSwitchBlock
            {
                SwitchCase = ToTypedSwitchCase(pair.Key, allocator),
                Body = pair.Value.BodyAsTypedExpressions(context, allocator, llvmInfo),
            };

            casesPtr[i] = block;
            i++;
        }

        var expr = new TypedSwitchExpr
        {
            Condition = _switchOn.AsTypedExpression(context, allocator, llvmInfo),
            Cases = new RaptorSlice<IntPtr> { Ptr = (IntPtr*)casesPtr, Length = _sections.Count },
            DefaultCase = _defaultBlock != null
                ? new RaptorMaybe<RaptorSlice<IntPtr>>(RaptorMaybeKind.Some, _defaultBlock.BodyAsTypedExpressions(context, allocator, llvmInfo))
                : new RaptorMaybe<RaptorSlice<IntPtr>>(RaptorMaybeKind.None, default),
        };

        return TypedExpression.Create(
            context,
            allocator,
            llvmInfo,
            Type(context),
            _buildState,
            expr,
            TypedExpr.TypedExprKind.Switch);
    }

    private TypedSwitchCase ToTypedSwitchCase(SwitchCase switchCase, MetaAllocator allocator)
    {
        return switchCase switch
        {
            IntCase intCase => TypedSwitchCase.Create(TypedSwitchCase.TypedSwitchCaseType.Integer, intCase.Value),
            EnumCase enumCase => ToTypedEnumSwitchCase(enumCase, allocator),
        };
    }

    private static unsafe TypedSwitchCase ToTypedEnumSwitchCase(EnumCase enumCase, MetaAllocator allocator)
    {
        string[] extracts = enumCase.Extracts;
        RaptorString* extractsPtr = allocator.Alloc<RaptorString>(extracts.Length);
        for (int j = 0; j < extracts.Length; j++)
        {
            extractsPtr[j] = new RaptorString(extracts[j]);
        }

        TypedSwitchCaseEnumData* dataPtr = allocator.Alloc<TypedSwitchCaseEnumData>();
        *dataPtr = new TypedSwitchCaseEnumData
        {
            VariantName = new RaptorString(enumCase.Value),
            Extracts = new RaptorSlice<RaptorString> { Ptr = extractsPtr, Length = extracts.Length },
        };

        return TypedSwitchCase.Create(TypedSwitchCase.TypedSwitchCaseType.Enum, (IntPtr)dataPtr);
    }
}
