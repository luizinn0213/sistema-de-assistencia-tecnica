using Assistencia.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Assistencia.Api.Tests;

/// <summary>
/// Inicia a API COMPLETA (pipeline, filtros, DI, controllers) sobre um
/// SQLite em memória exclusivo do teste. É o que torna os testes de
/// fronteira reais: passam pelo mesmo caminho de uma requisição HTTP.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conexaoMantida;
    private readonly string _stringConexao;
    private readonly bool _criarEsquema;

    public ProvedorDeLogsDeTeste Logs { get; } = new();

    public ApiFactory(bool criarEsquema = true)
    {
        _criarEsquema = criarEsquema;

        // Banco em memória compartilhado entre conexões, enquanto a
        // conexão mantida estiver aberta.
        _stringConexao =
            $"Data Source=file:api_{Guid.NewGuid():N}?mode=memory&cache=shared;Foreign Keys=False";

        _conexaoMantida = new SqliteConnection(_stringConexao);
        _conexaoMantida.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(
            "ConnectionStrings:DefaultConnection",
            _stringConexao);

        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddProvider(Logs);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        if (_criarEsquema)
        {
            using var escopo = host.Services.CreateScope();
            escopo.ServiceProvider
                .GetRequiredService<AppDbContext>()
                .Database.EnsureCreated();
        }

        return host;
    }

    public void ExecutarNoBanco(Action<AppDbContext> acao)
    {
        using var escopo = Services.CreateScope();
        var contexto = escopo.ServiceProvider
            .GetRequiredService<AppDbContext>();

        acao(contexto);
        contexto.SaveChanges();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _conexaoMantida.Dispose();
        }
    }
}

public sealed class ProvedorDeLogsDeTeste : ILoggerProvider
{
    private readonly List<RegistroDeLog> _registros = new();

    public IReadOnlyList<RegistroDeLog> Registros
    {
        get
        {
            lock (_registros)
            {
                return _registros.ToList();
            }
        }
    }

    public ILogger CreateLogger(string categoria) =>
        new LoggerDeTeste(categoria, _registros);

    public void Dispose()
    {
    }

    private sealed class LoggerDeTeste : ILogger
    {
        private readonly string _categoria;
        private readonly List<RegistroDeLog> _registros;

        public LoggerDeTeste(
            string categoria,
            List<RegistroDeLog> registros)
        {
            _categoria = categoria;
            _registros = registros;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel nivel) => true;

        public void Log<TState>(
            LogLevel nivel,
            EventId evento,
            TState estado,
            Exception? excecao,
            Func<TState, Exception?, string> formatador)
        {
            lock (_registros)
            {
                _registros.Add(new RegistroDeLog(
                    _categoria,
                    nivel,
                    formatador(estado, excecao),
                    excecao));
            }
        }
    }
}

public sealed record RegistroDeLog(
    string Categoria,
    LogLevel Nivel,
    string Mensagem,
    Exception? Excecao);
