using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using PortalProveedores.Api.ErrorHandling;

namespace PortalProveedores.IntegrationTests.Api;

/// <summary>
/// Casos del manejador que no pueden reproducirse con solicitudes HTTP reales en el servidor
/// de pruebas, como que el cliente cierre la conexión a mitad de la solicitud.
/// </summary>
public class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task CancellationByClient_IsHandledWithoutWritingAnErrorResponse()
    {
        var problemDetails = new RecordingProblemDetailsService();
        var handler = new GlobalExceptionHandler(problemDetails, NullLogger<GlobalExceptionHandler>.Instance);
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();
        var httpContext = new DefaultHttpContext { RequestAborted = aborted.Token };

        var handled = await handler.TryHandleAsync(httpContext, new OperationCanceledException(), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(499, httpContext.Response.StatusCode);
        Assert.False(problemDetails.WasCalled);
    }

    [Fact]
    public async Task CancellationNotCausedByClient_IsTreatedAsUnexpectedError()
    {
        var problemDetails = new RecordingProblemDetailsService();
        var handler = new GlobalExceptionHandler(problemDetails, NullLogger<GlobalExceptionHandler>.Instance);
        var httpContext = new DefaultHttpContext();

        await handler.TryHandleAsync(httpContext, new OperationCanceledException(), CancellationToken.None);

        Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        Assert.True(problemDetails.WasCalled);
    }

    private sealed class RecordingProblemDetailsService : IProblemDetailsService
    {
        public bool WasCalled { get; private set; }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            WasCalled = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            WasCalled = true;
            return ValueTask.FromResult(true);
        }
    }
}
