using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using Microsoft.AspNetCore.Localization;
using TrilhasCarreira.Infraestrutura.Memoria;
using TrilhasCarreira.Infraestrutura.Postgres;
using TrilhasCarreira.Web.Api;
using TrilhasCarreira.Web.Autenticacao;
using TrilhasCarreira.Web.Servicos;

var builder = WebApplication.CreateBuilder(args);

// ---- Banco de dados ----
var provedor = builder.Configuration["Banco:Provedor"] ?? "Postgres";
if (provedor.Equals("Memoria", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddInfraestruturaMemoria(builder.Configuration.GetValue("Banco:GerarDadosDemonstracao", true));
}
else
{
    var conexao = builder.Configuration.GetConnectionString("Trilhas")
                  ?? throw new InvalidOperationException("Configure ConnectionStrings:Trilhas (PostgreSQL).");
    builder.Services.AddInfraestruturaPostgres(conexao);
}

// ---- Autenticação e perfis ----
var modoAutenticacao = builder.Configuration["Autenticacao:Modo"] ?? "Desenvolvimento";
if (modoAutenticacao == "Desenvolvimento")
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("A autenticação de desenvolvimento só pode ser usada no ambiente Development.");
    builder.Services.AddAuthentication(AutenticacaoDesenvolvimentoHandler.Esquema)
        .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, AutenticacaoDesenvolvimentoHandler>(
            AutenticacaoDesenvolvimentoHandler.Esquema, _ => { });
}
else
{
    // SSO corporativo: adicione o pacote Microsoft.Identity.Web e troque por
    // builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
    //     .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));
    // O papel "RhAdmin" deve vir como role do aplicativo no Entra ID.
    throw new InvalidOperationException($"Modo de autenticação '{modoAutenticacao}' não configurado. Veja o README.");
}
builder.Services.AddAuthorization(o => o.AddPolicy(Perfis.RhAdmin, p => p.RequireRole(Perfis.RhAdmin)));

// ---- Serviços da aplicação ----
builder.Services.Configure<RegrasAcoesOptions>(builder.Configuration.GetSection(RegrasAcoesOptions.Secao));
builder.Services.Configure<IndicadoresOptions>(builder.Configuration.GetSection(IndicadoresOptions.Secao));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AcoesNecessariasService>();
builder.Services.AddScoped<CargoService>();
builder.Services.AddScoped<TrilhaService>();
builder.Services.AddScoped<IndicadoresService>();

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/", Perfis.RhAdmin);
    o.Conventions.AllowAnonymousToPage("/Error");
});
// Acentos saem como texto normal no HTML (e não como &#xE9;).
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

var ptBr = new CultureInfo("pt-BR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(ptBr),
    SupportedCultures = new[] { ptBr },
    SupportedUICultures = new[] { ptBr }
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapApiRh();
app.MapGet("/", () => Results.Redirect("/Indicadores"));

app.Run();
