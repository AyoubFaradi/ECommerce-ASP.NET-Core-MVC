using System.Diagnostics;

namespace Cartly_MVC.Middlewares;

// Écrit dans le journal chaque requête : méthode, adresse, code de réponse et durée.
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Les images, le CSS et le JavaScript ne sont pas journalisés.
        PathString path = context.Request.Path;
        if (Path.HasExtension(path))
        {
            await _next(context);
            return;
        }

        // Aller : la requête n'a pas encore atteint le contrôleur.
        string method = context.Request.Method;
        Stopwatch stopwatch = Stopwatch.StartNew();

        await _next(context);

        // Retour : la réponse est prête, son code est connu.
        _logger.LogInformation("{Method} {Path} -> {StatusCode} en {Duration} ms",
            method, path, context.Response.StatusCode, stopwatch.ElapsedMilliseconds);
    }
}
