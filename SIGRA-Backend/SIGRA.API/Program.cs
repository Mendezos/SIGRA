using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using SIGRA.Abstracciones.Conexion;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Servicios;
using SIGRA.API.Middlewares;
using SIGRA.API.Servicios;
using SIGRA.DA.Conexion;
using SIGRA.DA.Repositorios;
using SIGRA.DA.Servicios;
using SIGRA.Flujo.Flujos;
using SIGRA.Flujo.Servicios;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Configuración propia de cada computadora (por ejemplo, la conexión a su SQL Server). No se sube a Git.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddControllers().ConfigureApiBehaviorOptions(opciones =>
{
    opciones.InvalidModelStateResponseFactory = contexto =>
        new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new
        {
            mensaje = "Revise los datos enviados.",
            errores = contexto.ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .Select(x => $"El campo {x.Key} tiene un valor inválido.")
                .ToArray()
        });
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<SIGRA.API.Extensions.CarteraVendedor>();
builder.Services.AddScoped<IGestionCuentasDA, GestionCuentasDA>();
builder.Services.AddScoped<IGestionCuentasFlujo, GestionCuentasFlujo>();
builder.Services.AddScoped<IPasswordCuentasFlujo, PasswordCuentasFlujo>();
builder.Services.AddScoped<ITicketsDA, TicketsDA>();
builder.Services.AddScoped<ITicketsFlujo, TicketsFlujo>();
builder.Services.AddScoped<IGirasDA, GirasDA>();
builder.Services.AddScoped<IGirasFlujo, GirasFlujo>();
builder.Services.AddScoped<ResumenGiraFlujo>();
builder.Services.AddScoped<INotificacionesDA, NotificacionesDA>();
builder.Services.AddScoped<IExportacionService, ExportacionService>();
builder.Services.AddScoped<ICorreosPendientesService, CorreosPendientesService>();
builder.Services.AddSingleton(TimeProvider.System);
if (!builder.Configuration.GetValue<bool>("Pruebas:DesactivarServiciosEnSegundoPlano"))
    builder.Services.AddHostedService<SIGRA.API.Servicios.CorreosPendientesWorker>();

const string PoliticaCorsReact = "PoliticaCorsReact";
// Orígenes del frontend: por omisión los de Vite; se pueden cambiar en appsettings.Local.json ("Cors": { "Origenes": [ ... ] }).
var origenesCors = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() is { Length: > 0 } configurados
    ? configurados
    : new[] { "http://localhost:5173", "http://localhost:5174" };
builder.Services.AddCors(opciones =>
{
    opciones.AddPolicy(PoliticaCorsReact, politica =>
    {
        politica.WithOrigins(origenesCors)
                .AllowAnyHeader()
                .AllowAnyMethod();

    });
});

var jwtSecreto = builder.Configuration["Jwt:Secreto"]
    ?? throw new InvalidOperationException("Falta Jwt:Secreto en la configuracion.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "SIGRA.API";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "SIGRA.Frontend";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        // Evita que el handler renombre claims como "jti"/"sub" a URIs largas de WS-Fed al validar el token,
        // lo que rompía la búsqueda del claim "jti" en SesionActivaMiddleware y provocaba 401 falsos.
        opciones.MapInboundClaims = false;
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecreto)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization(opciones =>
{
    opciones.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddScoped<IConexionFactory, ConexionFactory>();

builder.Services.AddScoped<IUsuarioDA, UsuarioDA>();
builder.Services.AddScoped<IAuditoriaDA, AuditoriaDA>();
builder.Services.AddScoped<ITokenRecuperacionDA, TokenRecuperacionDA>();
builder.Services.AddScoped<IPoliticaSeguridadDA, PoliticaSeguridadDA>();
builder.Services.AddScoped<ISesionDA, SesionDA>();
builder.Services.AddScoped<IRolPermisoDA, RolPermisoDA>();
builder.Services.AddScoped<IRolDA, RolDA>();
builder.Services.AddScoped<IModuloDA, ModuloDA>();
builder.Services.AddScoped<IInventarioDA, InventarioDA>();
builder.Services.AddScoped<IAlquilerDA, AlquilerDA>();
builder.Services.AddScoped<IPlantillaContratoDA, PlantillaContratoDA>();
builder.Services.AddScoped<ICotizacionDA, CotizacionDA>();
builder.Services.AddScoped<IFacturaDA, FacturaDA>();
builder.Services.AddScoped<INotaCreditoDA, NotaCreditoDA>();
builder.Services.AddScoped<IEncuestaDA, EncuestaDA>();
builder.Services.AddScoped<IFrecuenciaDA, FrecuenciaDA>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IEncuestaCorreoService, EncuestaCorreoService>();

builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IJwtService, JwtService>();

builder.Services.AddScoped<IAutenticacionFlujo, AutenticacionFlujo>();
builder.Services.AddScoped<IPoliticaSeguridadFlujo, PoliticaSeguridadFlujo>();
builder.Services.AddScoped<ICuentaFlujo, CuentaFlujo>();
builder.Services.AddScoped<IRecuperacionPasswordFlujo, RecuperacionPasswordFlujo>();
builder.Services.AddScoped<IRolFlujo, RolFlujo>();
builder.Services.AddScoped<IModuloFlujo, ModuloFlujo>();
builder.Services.AddScoped<IInventarioFlujo, InventarioFlujo>();
builder.Services.AddScoped<IAlquilerFlujo, AlquilerFlujo>();
builder.Services.AddScoped<IPlantillaContratoFlujo, PlantillaContratoFlujo>();
builder.Services.AddScoped<ICotizacionFlujo, CotizacionFlujo>();
builder.Services.AddScoped<IFacturaFlujo, FacturaFlujo>();
builder.Services.AddScoped<INotaCreditoFlujo, NotaCreditoFlujo>();
builder.Services.AddScoped<IEncuestaFlujo, EncuestaFlujo>();
if (!builder.Configuration.GetValue<bool>("Pruebas:DesactivarServiciosEnSegundoPlano"))
{
    // Contratos: marca vencidos y envía las alertas por correo (CARR-005).
    builder.Services.AddHostedService<SIGRA.API.Servicios.ContratosVencimientoService>();

    // Frecuencias: revisa los vencimientos y envía las alertas (RCFR-003).
    builder.Services.AddHostedService<AlertasFrecuenciaHostedService>();

    // Agente de IA: detecta fallas repetidas y clientes con muchos reportes y avisa a los responsables (AIA-005 y AIA-007).
    builder.Services.AddHostedService<SIGRA.API.Servicios.AiaDeteccionHostedService>();

    // CRM: servicio de recordatorios (seguimientos, baterías, contactos periódicos) - T-02.
    builder.Services.AddHostedService<RecordatoriosCrmHostedService>();

    // Dashboard: envío semanal del reporte técnico (DAR-029).
    builder.Services.AddHostedService<SIGRA.API.Servicios.ReportesProgramadosService>();
}

builder.Services.AddScoped<IFrecuenciaFlujo, FrecuenciaFlujo>();

// CRM (Sprint 3): catálogos compartidos y los cuatro bloques de historias (módulo 9).
builder.Services.AddScoped<ICrmCatalogosDA, CrmCatalogosDA>();
builder.Services.AddScoped<IProgramacionReporteDA, ProgramacionReporteDA>();
builder.Services.AddScoped<IReporteTecnicoFlujo, ReporteTecnicoFlujo>();
builder.Services.AddScoped<IInicioDA, InicioDA>();
builder.Services.AddScoped<IInicioFlujo, InicioFlujo>();
builder.Services.AddScoped<IInformesDA, InformesDA>();
builder.Services.AddScoped<IInformesFlujo, InformesFlujo>();
builder.Services.AddScoped<IAlertasDA, AlertasDA>();
builder.Services.AddScoped<IAlertasFlujo, AlertasFlujo>();
builder.Services.AddScoped<IAiaDA, AiaDA>();
builder.Services.AddScoped<IAiaFlujo, AiaFlujo>();
builder.Services.AddScoped<IAiaConsultaDA, AiaConsultaDA>();
builder.Services.AddScoped<IAiaConsultasFlujo, AiaConsultasFlujo>();
builder.Services.AddScoped<IAiaAsistenteFlujo, AiaAsistenteFlujo>();
builder.Services.AddScoped<IAiaAyudasFlujo, AiaAyudasFlujo>();
// Conexión con Claude; la llave se lee de Aia:Claude:ApiKey (appsettings.Local.json o variable de entorno Aia__Claude__ApiKey).
builder.Services.AddHttpClient<IModeloIA, ClaudeModeloIA>();
builder.Services.AddScoped<IDashboardDA, DashboardDA>();
builder.Services.AddScoped<IDashboardFlujo, DashboardFlujo>();
builder.Services.AddScoped<ICrmAuditoriaDA, CrmAuditoriaDA>();
builder.Services.AddScoped<ICrmAuditoriaFlujo, CrmAuditoriaFlujo>();
builder.Services.AddScoped<ICrmClientesDA, CrmClientesDA>();
builder.Services.AddScoped<ICrmClientesFlujo, CrmClientesFlujo>();
builder.Services.AddScoped<ICrmCatalogosFlujo, CrmCatalogosFlujo>();
builder.Services.AddScoped<ICrmProspectosDA, CrmProspectosDA>();
builder.Services.AddScoped<ICrmProspectosFlujo, CrmProspectosFlujo>();
builder.Services.AddScoped<ICrmInteraccionesDA, CrmInteraccionesDA>();
builder.Services.AddScoped<ICrmInteraccionesFlujo, CrmInteraccionesFlujo>();
builder.Services.AddScoped<ICrmSeguimientosDA, CrmSeguimientosDA>();
builder.Services.AddScoped<ICrmSeguimientosFlujo, CrmSeguimientosFlujo>();
builder.Services.AddScoped<ICrmRecordatoriosDA, CrmRecordatoriosDA>();
builder.Services.AddScoped<ICrmRecordatoriosFlujo, CrmRecordatoriosFlujo>();

var app = builder.Build();

app.UseMiddleware<ManejadorGlobalExcepcionesMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors(PoliticaCorsReact);

app.UseAuthentication();
app.UseMiddleware<SesionActivaMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
