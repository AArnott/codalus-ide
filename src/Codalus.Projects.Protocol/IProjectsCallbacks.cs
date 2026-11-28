using Nerdbank.JsonRpc;
using PolyType;

namespace Codalus.Projects.Protocol;

/// <summary>Typed RPC contract for the ProjectsCallbacks endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IProjectsCallbacks
{
    void SolutionChanged(SolutionInfo p);

    void ProjectEvaluated(ProjectInfo p);

    void EvaluationProgress(EvaluationProgressParams p);

    void CompilerInputs(CompilerInputsInfo p);

    void DesignTimeProgress(DesignTimeProgressParams p);

    void RestoreOutput(RestoreOutputParams p);

    void RestoreState(RestoreStateParams p);

    void Log(LogParams p);

    void BuildOutput(BuildOutputParams p);

    void BuildDiagnostic(BuildDiagnosticInfo p);

    void ItemFilesChanged(FilesChangedParams p);

    void EfOutput(EfOutputParams p);

    void ScaffoldOutput(ScaffoldOutputParams p);

    void WcfReferenceOutput(ScaffoldOutputParams p);

    void PackageSignInMessage(PackageSignInMessage p);

}
