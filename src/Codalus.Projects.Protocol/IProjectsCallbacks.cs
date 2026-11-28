using Nerdbank.JsonRpc;
using PolyType;
using PolyType.Abstractions;

namespace Codalus.Projects.Protocol;

/// <summary>Typed RPC contract for the ProjectsCallbacks endpoint.</summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IProjectsCallbacks
{
    [MethodShape(Name = ProjectMethods.SolutionChanged)]
    void SolutionChanged(SolutionInfo p);

    [MethodShape(Name = ProjectMethods.ProjectEvaluated)]
    void ProjectEvaluated(ProjectInfo p);

    [MethodShape(Name = ProjectMethods.EvaluationProgress)]
    void EvaluationProgress(EvaluationProgressParams p);

    [MethodShape(Name = ProjectMethods.CompilerInputs)]
    void CompilerInputs(CompilerInputsInfo p);

    [MethodShape(Name = ProjectMethods.DesignTimeProgress)]
    void DesignTimeProgress(DesignTimeProgressParams p);

    [MethodShape(Name = ProjectMethods.RestoreOutput)]
    void RestoreOutput(RestoreOutputParams p);

    [MethodShape(Name = ProjectMethods.RestoreState)]
    void RestoreState(RestoreStateParams p);

    [MethodShape(Name = ProjectMethods.Log)]
    void Log(LogParams p);

    [MethodShape(Name = ProjectMethods.BuildOutput)]
    void BuildOutput(BuildOutputParams p);

    [MethodShape(Name = ProjectMethods.BuildDiagnostic)]
    void BuildDiagnostic(BuildDiagnosticInfo p);

    [MethodShape(Name = ItemMethods.FilesChanged)]
    void ItemFilesChanged(FilesChangedParams p);

    [MethodShape(Name = EfMethods.Output)]
    void EfOutput(EfOutputParams p);

    [MethodShape(Name = ScaffoldMethods.Output)]
    void ScaffoldOutput(ScaffoldOutputParams p);

    [MethodShape(Name = WcfReferenceMethods.Output)]
    void WcfReferenceOutput(ScaffoldOutputParams p);

    [MethodShape(Name = PackageMethods.SignInMessage)]
    void PackageSignInMessage(PackageSignInMessage p);

}
