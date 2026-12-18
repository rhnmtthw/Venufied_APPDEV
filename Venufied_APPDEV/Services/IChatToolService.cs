using Venufied_APPDEV.Models;
using System.Text.Json.Nodes;

namespace Venufied_APPDEV.Services
{
    public interface IChatToolService
    {
        IReadOnlyList<object> GetFunctionDeclarations();

        Task<ChatToolResult> ExecuteAsync(string name, JsonObject args, int userId);
    }
}
