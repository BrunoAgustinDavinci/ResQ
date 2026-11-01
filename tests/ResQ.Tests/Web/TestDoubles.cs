using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.FileProviders;

namespace ResQ.Tests.Web;

/// <summary>
/// Implementacion minima de ISession respaldada por un diccionario en memoria.
/// AccountController usa HttpContext.Session para pasar datos entre el paso 1
/// (Login) y el paso 2 (VerificarMFA) del flujo de MFA; DefaultHttpContext no
/// trae una implementacion utilizable sin este doble.
/// </summary>
internal sealed class FakeSession : ISession
{
    private readonly Dictionary<string, byte[]> _store = new();

    public bool IsAvailable => true;
    public string Id => "fake-session";
    public IEnumerable<string> Keys => _store.Keys;

    public void Clear() => _store.Clear();
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void Remove(string key) => _store.Remove(key);
    public void Set(string key, byte[] value) => _store[key] = value;
    public bool TryGetValue(string key, out byte[] value) => _store.TryGetValue(key, out value!);
}

internal sealed class FakeSessionFeature : ISessionFeature
{
    public ISession Session { get; set; } = new FakeSession();
}

/// <summary>
/// Registra si se llamo a SignInAsync (y con que claims), sin depender del
/// pipeline de autenticacion real. Los demas metodos no se usan en el flujo de
/// MFA y tiran si se llaman, para que un uso inesperado falle el test en vez de
/// pasar en silencio.
/// </summary>
internal sealed class FakeAuthenticationService : IAuthenticationService
{
    public bool SignInFueLlamado { get; private set; }
    public ClaimsPrincipal? PrincipalRecibido { get; private set; }
    public AuthenticationProperties? PropiedadesRecibidas { get; private set; }

    /// <summary>La sesion actual: el mismo usuario del contexto, con una cookie persistente.</summary>
    public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
        Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(
            context.User, new AuthenticationProperties { IsPersistent = true }, scheme ?? "Cookies")));

    public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
        throw new NotImplementedException();

    public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
        throw new NotImplementedException();

    public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
    {
        SignInFueLlamado = true;
        PrincipalRecibido = principal;
        PropiedadesRecibidas = properties;
        return Task.CompletedTask;
    }

    public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
        Task.CompletedTask;
}

/// <summary>
/// RedirectToAction resuelve el IUrlHelper del controller aunque no genere
/// ninguna URL en la respuesta (solo lo guarda en el resultado). Sin esto,
/// el getter Controller.Url intenta pedir IUrlHelperFactory al contenedor y
/// revienta. Solo se implementa IsLocalUrl, que es lo unico que el codigo
/// de AccountController usa realmente.
/// </summary>
internal sealed class FakeUrlHelper : Microsoft.AspNetCore.Mvc.IUrlHelper
{
    public Microsoft.AspNetCore.Mvc.ActionContext ActionContext { get; }
    public FakeUrlHelper(Microsoft.AspNetCore.Mvc.ActionContext actionContext) => ActionContext = actionContext;
    public string? Action(Microsoft.AspNetCore.Mvc.Routing.UrlActionContext actionContext) => throw new NotImplementedException();
    public string? Content(string? contentPath) => throw new NotImplementedException();
    public bool IsLocalUrl(string? url) => !string.IsNullOrEmpty(url) && url.StartsWith('/');
    public string? Link(string? routeName, object? values) => throw new NotImplementedException();
    public string? RouteUrl(Microsoft.AspNetCore.Mvc.Routing.UrlRouteContext routeContext) => throw new NotImplementedException();
}

internal sealed class NoopTempDataProvider : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}

/// <summary>MAPA-01: nunca pega a Nominatim de verdad en un test. Devuelve
/// coordenadas fijas salvo que se le pida explicitamente devolver null.</summary>
internal sealed class FakeGeocodificacionService : ResQ.Application.Interfaces.IGeocodificacionService
{
    private readonly (double Lat, double Lng)? _resultado;

    public FakeGeocodificacionService((double Lat, double Lng)? resultado = null) => _resultado = resultado;

    public Task<(double Lat, double Lng)?> GeocodificarAsync(string direccion) => Task.FromResult(_resultado);
}

/// <summary>Stub minimo de IWebHostEnvironment; los tests de MFA no dependen de sus valores.</summary>
internal sealed class FakeWebHostEnvironment : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "ResQ.Tests";
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public string EnvironmentName { get; set; } = "Development";
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public string WebRootPath { get; set; } = AppContext.BaseDirectory;
}
