using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Cybereyes.Api.Rmm.ConfigPolicies;
using Cybereyes.Api.Rmm.Nats;
using Cybereyes.Core.Persistence;
using Cybereyes.Core.Rmm;

namespace Cybereyes.Api.Tests;

public sealed partial class AgentTests
{
    private static List<string> EnvOf(IReadOnlyDictionary<string, object?> request) =>
        ((IEnumerable<object?>)request["env_vars"]!).Cast<string>().ToList();

    private async Task<int> ClientOfAsync(HttpClient admin, int pk) =>
        (await admin.GetFromJsonAsync<JsonElement>($"/api/agents/{pk}")).GetProperty("clientId").GetInt32();

    private int ScriptRuns(FakeAgent agent)
    {
        lock (agent.Received)
        {
            return agent.Received.Count(r => r.GetString("func") == "runscriptfull");
        }
    }

    private IReadOnlyDictionary<string, object?> LastScript(FakeAgent agent)
    {
        lock (agent.Received)
        {
            return agent.Received.Last(r => r.GetString("func") == "runscriptfull");
        }
    }

    [Fact]
    public async Task ConfigPolicy_SupportAccountPasswordStaysInTheVault_AndAChangeIsAppliedAutomatically()
    {
        var (admin, pk, agent) = await FakeAgentAsync("Cliente GPO suporte", "windows", r => r.GetString("func") == "runscriptfull" ? PolicyReply(r) : null);
        await using var _ = agent;
        var clientId = await ClientOfAsync(admin, pk);

        var missing = await admin.PostAsJsonAsync("/api/config-policies", Policy(clientId, "Conta de suporte",
            [new { type = "supportaccount", config = new { name = "suporte" } }]));
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Contains("settings[0].password", await missing.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var created = await admin.PostAsJsonAsync("/api/config-policies", Policy(clientId, "Conta de suporte",
            [new { type = "supportaccount", config = new { name = "suporte", fullName = "Suporte TI", password = "Senha-Forte-123", admin = true, hidden = true } }]));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Senha-Forte-123", body, StringComparison.Ordinal);
        Assert.DoesNotContain("passwordEncrypted", body, StringComparison.Ordinal);
        var policy = JsonNode.Parse(body)!;
        var policyId = policy["id"]!.GetValue<int>();
        var setting = policy["settings"]![0]!;
        Assert.True(setting["config"]!["hasPassword"]!.GetValue<bool>());

        await UntilAsync(async () =>
            (await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{policyId}/machines"))[0].GetProperty("status").GetString() == "ok");
        var sent = LastScript(agent);
        var code = ((IReadOnlyDictionary<string, object?>)sent["payload"]!).GetString("code")!;
        Assert.DoesNotContain("Senha-Forte-123", code, StringComparison.Ordinal);
        var config = PlanOf(sent)["apply"]![0]!["config"]!;
        Assert.Null(config["passwordEncrypted"]);
        Assert.Equal("CYBEREYES_SEGREDO_1", config["passwordEnv"]!.GetValue<string>());
        Assert.Contains($"CYBEREYES_SEGREDO_1={Convert.ToBase64String(Encoding.UTF8.GetBytes("Senha-Forte-123"))}", EnvOf(sent));
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var state = await scope.ServiceProvider.GetRequiredService<CybereyesDbContext>().AgentConfigStates.AsNoTracking().SingleAsync(s => s.AgentId == pk);
            Assert.DoesNotContain("passwordEncrypted", state.Applied, StringComparison.Ordinal);
        }

        // Salvar sem senha nova mantem a guardada: nada e reenviado.
        var runs = ScriptRuns(agent);
        var keep = await admin.PutAsJsonAsync($"/api/config-policies/{policyId}", Policy(clientId, "Conta de suporte",
            [new { type = "supportaccount", id = setting["id"]!.GetValue<string>(), config = new { name = "suporte", fullName = "Suporte TI", admin = true, hidden = true } }]));
        Assert.Equal(HttpStatusCode.OK, keep.StatusCode);
        await fixture.Services.GetRequiredService<ConfigPolicyReconciler>().RunOnceAsync(wait: true, CancellationToken.None);
        Assert.Equal(runs, ScriptRuns(agent));

        // Senha nova: a maquina recebe sozinha.
        var change = await admin.PutAsJsonAsync($"/api/config-policies/{policyId}", Policy(clientId, "Conta de suporte",
            [new { type = "supportaccount", id = setting["id"]!.GetValue<string>(), config = new { name = "suporte", fullName = "Suporte TI", password = "Outra-Senha-456", admin = true, hidden = true } }]));
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        await UntilAsync(() => Task.FromResult(ScriptRuns(agent) > runs));
        Assert.Contains($"CYBEREYES_SEGREDO_1={Convert.ToBase64String(Encoding.UTF8.GetBytes("Outra-Senha-456"))}", EnvOf(LastScript(agent)));
    }

    [Fact]
    public async Task ConfigPolicy_AuditModeReportsWithoutApplying_AndRaisesTheAlert()
    {
        var (admin, pk, agent) = await FakeAgentAsync("Cliente GPO auditar", "windows", r => r.GetString("func") == "runscriptfull" ? PolicyReply(r) : null);
        await using var _ = agent;
        var clientId = await ClientOfAsync(admin, pk);
        object[] settings = [new { type = "autorun", config = new { } }];

        var created = await admin.PostAsJsonAsync("/api/config-policies", Policy(clientId, "Base de seguranca", settings, mode: "audit", alertOnFailure: true));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var policyId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        await UntilAsync(async () =>
            (await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{policyId}/machines"))[0].GetProperty("status").GetString() == "noncompliant");
        Assert.True(PlanOf(LastScript(agent))["apply"]![0]!["audit"]!.GetValue<bool>());
        var list = Assert.Single((await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies?clientId={clientId}")).EnumerateArray());
        Assert.Equal("audit", list.GetProperty("mode").GetString());
        Assert.Equal(1, list.GetProperty("machines").GetProperty("noncompliant").GetInt32());
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CybereyesDbContext>();
            Assert.Equal("[]", (await db.AgentConfigStates.AsNoTracking().SingleAsync(s => s.AgentId == pk)).Applied);
            var alert = await db.Alerts.AsNoTracking().SingleAsync(a => a.AgentId == pk && a.AlertType == AlertTypes.ConfigPolicy);
            Assert.False(alert.Resolved);
            Assert.Contains("fora do padrao", alert.Message, StringComparison.Ordinal);
        }

        // Passando a aplicar, a maquina fica em dia e o alerta e resolvido.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/config-policies/{policyId}",
            Policy(clientId, "Base de seguranca", settings, mode: "enforce", alertOnFailure: true))).StatusCode);
        await UntilAsync(async () =>
            (await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{policyId}/machines"))[0].GetProperty("status").GetString() == "ok");
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CybereyesDbContext>();
            Assert.True((await db.Alerts.AsNoTracking().SingleAsync(a => a.AgentId == pk && a.AlertType == AlertTypes.ConfigPolicy)).Resolved);
        }
    }

    [Fact]
    public async Task ConfigPolicy_GlobalPolicy_Clone_ExceptionWithDate_Window_AndComplianceReport()
    {
        var (admin, pk, agent) = await FakeAgentAsync("Cliente GPO global", "windows", r => r.GetString("func") == "runscriptfull" ? PolicyReply(r) : null);
        await using var _ = agent;
        var clientId = await ClientOfAsync(admin, pk);
        // So esta maquina e Windows 10 (as dos outros testes nao informam o sistema): a politica global filtra por ela.
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<CybereyesDbContext>().Agents.Where(a => a.Id == pk)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.OperatingSystem, "Windows 10 Pro, 64 bit (build 19045)"));
        }

        var global = await admin.PostAsJsonAsync("/api/config-policies", new
        {
            clientId = (int?)null, name = "Padrao global", enabled = true, mode = "enforce", priority = 0, target = "all", osFilter = "windows10",
            settings = new object[] { new { type = "logonscreen", config = new { requireCtrlAltDel = true, hideLastUser = true } } },
        });
        Assert.Equal(HttpStatusCode.Created, global.StatusCode);
        var globalPolicy = await global.Content.ReadFromJsonAsync<JsonElement>();
        var globalId = globalPolicy.GetProperty("id").GetInt32();
        Assert.Equal("Todos os clientes", globalPolicy.GetProperty("clientName").GetString());
        await UntilAsync(async () => (await admin.GetFromJsonAsync<JsonElement>($"/api/agents/{pk}/config-policies")).GetProperty("status").GetString() == "ok");
        var machines = await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{globalId}/machines");
        Assert.Equal(pk, Assert.Single(machines.EnumerateArray()).GetProperty("agentId").GetInt32());

        // Clonar para o cliente: nasce no modo auditar, com alvo em todas as maquinas.
        var clone = await admin.PostAsJsonAsync($"/api/config-policies/{globalId}/clone", new { clientId, name = "Padrao do cliente" });
        Assert.Equal(HttpStatusCode.Created, clone.StatusCode);
        var cloned = await clone.Content.ReadFromJsonAsync<JsonElement>();
        var cloneId = cloned.GetProperty("id").GetInt32();
        Assert.Equal(clientId, cloned.GetProperty("clientId").GetInt32());
        Assert.Equal("audit", cloned.GetProperty("mode").GetString());
        Assert.Equal("logonscreen", Assert.Single(cloned.GetProperty("settings").EnumerateArray()).GetProperty("type").GetString());

        // Exceção ate amanha: a maquina aparece como exceção, com o motivo.
        var tomorrow = DateTime.UtcNow.AddDays(2).ToString("yyyy-MM-dd");
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/config-policies/{cloneId}", Policy(clientId, "Padrao do cliente",
            [new { type = "logonscreen", config = new { requireCtrlAltDel = true, hideLastUser = true } }], mode: "audit",
            exceptions: [new { agentId = pk, until = tomorrow, reason = "Maquina da diretoria" }]))).StatusCode);
        var excepted = Assert.Single((await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{cloneId}/machines")).EnumerateArray());
        Assert.Equal("excepted", excepted.GetProperty("status").GetString());
        Assert.Contains("Maquina da diretoria", excepted.GetProperty("exception").GetString(), StringComparison.Ordinal);

        // Janela fechada (so daqui a tres dias): a configuracao nova espera.
        var day = ((int)DateTime.UtcNow.DayOfWeek + 3) % 7;
        var windowed = await admin.PostAsJsonAsync("/api/config-policies", Policy(clientId, "Aviso fora do horario",
            [new { type = "logonmessage", config = new { title = "Aviso", text = "Uso restrito" } }], window: new { days = new[] { day }, start = "08:00", end = "09:00" }));
        Assert.Equal(HttpStatusCode.Created, windowed.StatusCode);
        var windowedId = (await windowed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await fixture.Services.GetRequiredService<ConfigPolicyReconciler>().RunOnceAsync(wait: true, CancellationToken.None);
        var waiting = Assert.Single((await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{windowedId}/machines")).EnumerateArray());
        Assert.Equal("waiting", Assert.Single(waiting.GetProperty("settings").EnumerateArray()).GetProperty("status").GetString());
        Assert.DoesNotContain(PlanOf(LastScript(agent))["apply"]!.AsArray(), i => i!["type"]!.GetValue<string>() == "logonmessage");

        // Relatorio de conformidade: resumo por cliente, maquinas do cliente e CSV.
        var report = await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/compliance?clientId={clientId}");
        Assert.Contains(report.GetProperty("clients").EnumerateArray(), c => c.GetProperty("clientId").GetInt32() == clientId);
        Assert.Equal(pk, Assert.Single(report.GetProperty("machines").EnumerateArray()).GetProperty("agentId").GetInt32());
        var csv = await admin.GetAsync($"/api/config-policies/compliance.csv?clientId={clientId}");
        Assert.Equal("text/csv", csv.Content.Headers.ContentType?.MediaType);
        var text = Encoding.UTF8.GetString(await csv.Content.ReadAsByteArrayAsync());
        Assert.StartsWith("\uFEFFCliente;Setor;Maquina", text, StringComparison.Ordinal);
        Assert.Contains("host-windows", text, StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/config-policies/{globalId}")).StatusCode);
    }

    [Fact]
    public void ConfigPolicy_ValidatesTheNewSettings()
    {
        static string? FieldOf(string type, object config, Func<string, string>? encrypt = null)
        {
            var (ok, field, _) = ConfigSettings.Validate(type, JsonNode.Parse(JsonSerializer.Serialize(config)) as JsonObject,
                new ConfigValidationContext(_ => true, encrypt, TimeProvider.System));
            return ok is null ? field : null;
        }
        Assert.Equal("path", FieldOf("networkdrive", new { letter = "S", path = "C:\\pasta" }));
        Assert.Null(FieldOf("networkdrive", new { letter = "s:", path = "\\\\servidor\\setor\\financeiro" }));
        Assert.Equal("letter", FieldOf("networkdrive", new { letter = "C", path = "\\\\servidor\\setor" }));
        Assert.Equal("driver", FieldOf("printer", new { kind = "ip", name = "Recepcao", address = "10.0.0.20" }));
        Assert.Null(FieldOf("printer", new { kind = "shared", path = "\\\\servidor\\Recepcao", isDefault = true }));
        Assert.Equal("password", FieldOf("supportaccount", new { name = "suporte", password = "curta" }, s => "v1:" + s));
        Assert.Equal("password", FieldOf("supportaccount", new { name = "suporte", password = "Senha-Forte-123" }));
        Assert.Null(FieldOf("supportaccount", new { name = "suporte", password = "Senha-Forte-123" }, s => "v1:" + s));
        Assert.Equal("names", FieldOf("blockedapps", new { names = new[] { "C:\\jogos\\jogo.exe" } }));
        Assert.Equal("keyboard", FieldOf("regional", new { language = "pt-BR", keyboard = "abnt2" }));
        Assert.Equal("asrGroups", FieldOf("defenderadvanced", new { asrMode = "block" }));
        Assert.Equal("forcedExtensions", FieldOf("browseritems", new { browsers = new[] { "chrome" }, forcedExtensions = new[] { "nao-e-um-id" } }));
        Assert.Null(FieldOf("localadmins", new { mode = "enforce", members = new[] { "suporte", "EMPRESA\\ti" } }));

        // A senha cifrada nao sai para a tela.
        var display = ConfigSettings.ForDisplay("supportaccount", new JsonObject { ["name"] = "suporte", ["passwordEncrypted"] = "v1:x", ["passwordVersion"] = "1" });
        Assert.Null(display["passwordEncrypted"]);
        Assert.True(display["hasPassword"]!.GetValue<bool>());
    }
}
