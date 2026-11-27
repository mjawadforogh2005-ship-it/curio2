using Microsoft.AspNetCore.Components;
using TeachBackAI.Web.Services;
namespace TeachBackAI.Web.Components.Shared;

public abstract class WorkspacePage : ComponentBase
{
    [Inject] protected Classroom Classroom { get; set; } = null!;
    [Inject] private IHttpContextAccessor Context { get; set; } = null!;
    protected Guid Owner => (Guid)Context.HttpContext!.Items["owner"]!;
}
