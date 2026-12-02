using CodeLens.Web.Models;

namespace CodeLens.Web.Preview;

public sealed record PreviewScreen(string Id, string Label, WorkspaceView View);
