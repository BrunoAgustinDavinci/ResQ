using Microsoft.EntityFrameworkCore;
using ResQ.Infrastructure.Data;
using ResQ.Infrastructure.Repositories;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Los User Secrets solo se cargan automaticamente cuando el entorno es Development.
// Si la consola quedo con ASPNETCORE_ENVIRONMENT en otro valor, la clave parecia
// no existir y la app no arrancaba. Se agregan siempre: en el servidor el archivo
// de secretos no existe (optional) y la clave llega por la variable Encryption__Key,
// que ademas pisa a este origen por tener mayor precedencia.
builder.Configuration.AddUserSecrets<Program>(optional: true);

// Respaldo local: si por cualquier motivo la consola no encuentra el archivo de
// User Secrets (perfil distinto, APPDATA redirigido), la clave se puede dejar en
// appsettings.Local.json, que esta en .gitignore y nunca se sube al repositorio.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Mensajes de enlace de modelo (los que no definen los atributos) en español.
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Completá este campo.");
    m.SetMissingBindRequiredValueAccessor(campo => $"Falta el valor de {campo}.");
    m.SetMissingKeyOrValueAccessor(() => "Falta un valor.");
    m.SetValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
    m.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"El valor '{valor}' no es válido para {campo}.");
    m.SetUnknownValueIsInvalidAccessor(campo => $"El valor ingresado no es válido para {campo}.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor ingresado no es válido.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
    m.SetValueMustBeANumberAccessor(campo => $"{campo} tiene que ser un número.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Tiene que ser un número.");
});

// Configurar DbContext
builder.Services.AddDbContext<ResQDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Registrar repositorios
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

// Registrar servicios de aplicación
builder.Services.AddScoped<IFormularioService, FormularioService>();
builder.Services.AddHttpClient<IGeocodificacionService, ResQ.Application.Services.GeocodificacionService>(client =>
{
    // MAPA-01: Nominatim exige un User-Agent que identifique la aplicacion.
    client.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("ResQ-DDA-SanMiguel/1.0 (proyecto de tesis academica)");
    client.Timeout = TimeSpan.FromSeconds(5);
});
// DIR-01: buscador de calles y direcciones de la API oficial Georef (sin clave).
builder.Services.AddHttpClient<IGeorefService, ResQ.Application.Services.GeorefService>(client =>
{
    client.BaseAddress = new Uri("https://apis.datos.gob.ar/georef/api/");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IReporteService, ReporteService>();
builder.Services.AddScoped<IExportacionService, ExportacionService>();
builder.Services.AddScoped<IImportacionService, ImportacionService>();
builder.Services.AddScoped<IEntidadService, EntidadService>();
builder.Services.AddScoped<ICatalogoService, CatalogoService>();
builder.Services.AddScoped<IHistorialService, HistorialService>();
builder.Services.AddScoped<IComentarioService, ComentarioService>();
builder.Services.AddScoped<IAdministracionService, AdministracionService>();
builder.Services.AddScoped<ITurnoService, TurnoService>();
builder.Services.AddScoped<INotificacionService, NotificacionService>();
builder.Services.AddScoped<IGrupoFamiliarService, GrupoFamiliarService>();
builder.Services.AddScoped<IFormularioExternoService, FormularioExternoService>();
// FORM-EXT: contadores del limite de envios de la pagina publica.
builder.Services.AddMemoryCache();

// NOT-01: manda los mails pendientes y arma los recordatorios de turnos aunque
// nadie tenga la aplicacion abierta.
builder.Services.AddHostedService<ResQ.Web.Servicios.AvisosEnSegundoPlano>();
builder.Services.AddScoped<ITokenAutenticacionService, TokenAutenticacionService>();
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();

// AdjuntoService necesita la ruta fisica donde guardar los archivos. Se resuelve
// aca (la capa Web es la que conoce el hosting) y se le pasa como string, para
// que la capa Application no dependa de IWebHostEnvironment.
// Va en App_Data y NO en wwwroot: todo lo de wwwroot se sirve sin pedir sesion,
// y los adjuntos de un caso no pueden quedar abiertos a quien tenga el link.
// Se entregan por HomeController.DescargarAdjunto, que exige estar logueado.
// En Azure se pisa con la variable Adjuntos__Ruta (ej. /home/data): la carpeta de
// la app se reemplaza en cada deploy y los adjuntos se perderian.
var rutaAdjuntos = builder.Configuration["Adjuntos:Ruta"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data");
builder.Services.AddScoped<IAdjuntoService>(sp => new AdjuntoService(
    sp.GetRequiredService<ResQDbContext>(),
    rutaAdjuntos,
    sp.GetRequiredService<EncryptionService>()));

// Servicio de encriptación AES-256.
// La clave nunca se guarda en appsettings.json porque ese archivo esta versionado.
// Se toma de User Secrets en desarrollo o de la variable de entorno Encryption__Key
// en produccion. Si falta, la aplicacion no arranca: es preferible a levantar con
// una clave vacia y escribir datos sensibles mal protegidos.
var encryptionKey = builder.Configuration["Encryption:Key"];
if (string.IsNullOrWhiteSpace(encryptionKey))
{
    throw new InvalidOperationException(
        "Falta la clave de encriptacion (Encryption:Key).\n" +
        "En desarrollo, configurala con User Secrets:\n" +
        "  dotnet user-secrets set \"Encryption:Key\" \"<clave de 32 caracteres>\" --project src/ResQ.Web\n" +
        "En produccion, definila como variable de entorno Encryption__Key.\n" +
        $"Entorno actual: {builder.Environment.EnvironmentName}.");
}
builder.Services.AddSingleton(new ResQ.Application.Services.EncryptionService(encryptionKey));

// Servicio de email
var smtpSettings = builder.Configuration.GetSection("SmtpSettings").Get<ResQ.Application.Services.SmtpSettings>()
    ?? new ResQ.Application.Services.SmtpSettings();
builder.Services.AddSingleton(smtpSettings);
builder.Services.AddScoped<ResQ.Application.Services.EmailService>();

// Configurar autenticación con cookies
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);   // inactividad; con "Recordarme" el login pone 7 dias
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        // Si el admin le cambió el mail o el rol, o lo eliminó, la sesión abierta deja de valer.
        // Tambien si el mismo usuario inicio sesion en otro lado (gana el ultimo login).
        options.Events.OnValidatePrincipal = async ctx =>
        {
            if (!ResQ.Web.Servicios.IdentidadUsuario.EsSesionVigente(ctx.Principal!))
            {
                // Aviso para la pantalla de ingreso: la sesion se cerro porque entraron con este usuario en otro lado.
                ctx.HttpContext.Response.Cookies.Append("resq_sesion_desplazada", "1", new CookieOptions
                {
                    MaxAge = TimeSpan.FromMinutes(5), HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax
                });
                ctx.RejectPrincipal();
                await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(ctx.HttpContext, CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var usuarios = ctx.HttpContext.RequestServices.GetRequiredService<ResQ.Application.Interfaces.IUsuarioService>();
            ResQ.Application.DTOs.UsuarioDto? vigente;
            try
            {
                vigente = int.TryParse(ctx.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id)
                    ? await usuarios.GetByIdAsync(id) : null;
            }
            catch
            {
                // Sin base no se puede revalidar: la sesion sigue y la pagina de "servicio no disponible" puede mostrarse.
                return;
            }
            if (vigente == null
                || !string.Equals(vigente.Mail, ctx.Principal!.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value, StringComparison.OrdinalIgnoreCase)
                || vigente.NombreRol != ctx.Principal.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value)
            {
                ctx.RejectPrincipal();
                await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(ctx.HttpContext, CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

// Configurar autorización
builder.Services.AddAuthorization();

// Configurar sesiones
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// SEG-06: cifra lo que haya quedado en claro (datos semilla, lo cargado antes de
// cifrar un campo, adjuntos viejos). Es idempotente, asi que corre en cada arranque.
using (var scope = app.Services.CreateScope())
{
    try
    {
        await new MantenimientoService(
            scope.ServiceProvider.GetRequiredService<ResQDbContext>(),
            scope.ServiceProvider.GetRequiredService<EncryptionService>(),
            rutaAdjuntos).CifrarDatosEnClaroAsync();
        await MantenimientoService.RecalcularEdadesAsync(scope.ServiceProvider.GetRequiredService<ResQDbContext>());
    }
    catch (Exception ex)
    {
        // Si la base no esta disponible la app arranca igual: el cifrado se
        // reintenta en el proximo inicio.
        app.Logger.LogError(ex, "No se pudieron cifrar los datos en claro al iniciar");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// APK: el WebView se identifica con "ResQApp" (ver mobile/capacitor.config.json). Las pantallas que no
// existen en el celular se bloquean aca, aunque se llegue por una notificacion o un link: vuelve al inicio.
var soloEscritorio = new[] { "/CasosExternos", "/Administracion", "/Reportes", "/Usuario", "/Configuraciones", "/Formulario" };
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Headers.UserAgent.ToString().Contains("ResQApp")
        && soloEscritorio.Any(r => ctx.Request.Path.StartsWithSegments(r, StringComparison.OrdinalIgnoreCase)))
    {
        ctx.Response.Redirect("/?noDisponible=1");
        return;
    }
    await next();
});

app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();