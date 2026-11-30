using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Cybereyes.Api.Rmm.ConfigPolicies;
using Cybereyes.Api.Rmm.Nats;
using Cybereyes.Core.Persistence;
using Cybereyes.Core.Rmm;

namespace Cybereyes.Api.Tests;

public sealed partial class AgentTests
{
    private static readonly byte[] Png1x1 =
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    /// <summary>Plano que o servidor embutiu no win-politicas.ps1 ($Entrada em base64).</summary>
    private static JsonObject PlanOf(IReadOnlyDictionary<string, object?> request)
    {
        var code = ((IReadOnlyDictionary<string, object?>)request["payload"]!).GetString("code")!;
        var b64 = Regex.Match(code, @"\$Entrada = '([A-Za-z0-9+/=]+)'").Groups[1].Value;
        return (JsonObject)JsonNode.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(b64)))!;
    }

    /// <summary>Agente que "aplica" tudo: applied para o que chega em apply e removed para o que chega em remove.</summary>
    private static Dictionary<string, object?> PolicyReply(IReadOnlyDictionary<string, object?> request)
    {
        var plan = PlanOf(request);
        var results = (plan["apply"] as JsonArray ?? []).Select(i => new { key = i!["key"]!.GetValue<string>(), status = "applied", message = "" })
            .Concat((plan["remove"] as JsonArray ?? []).Select(i => new { key = i!["key"]!.GetValue<string>(), status = "removed", message = "" }));
        var json = JsonSerializer.Serialize(new { results });
        return new Dictionary<string, object?>
        {
            ["stdout"] = $"JSONB64:{Convert.ToBase64String(Encoding.UTF8.GetBytes(json))}\r\n", ["stderr"] = "", ["retcode"] = 0,
            ["execution_time"] = 2.0, ["id"] = 0,
        };
    }

    private async Task<int> UploadPolicyImageAsync(HttpClient admin, int clientId)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(clientId.ToString(System.Globalization.CultureInfo.InvariantCulture)), "clientId");
        var file = new ByteArrayContent(Png1x1);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "logo.png");
        var response = await admin.PostAsync("/api/config-policies/files", form);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    /// <summary>Roda o aplicador ate a condicao valer (o servico em segundo plano tambem pode ter pegado a maquina).</summary>
    private async Task UntilAsync(Func<Task<bool>> condition)
    {
        var reconciler = fixture.Services.GetRequiredService<ConfigPolicyReconciler>();
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (!await condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "o aplicador das politicas nao chegou ao estado esperado");
            await reconciler.RunOnceAsync(wait: true, CancellationToken.None);
            await Task.Delay(200);
        }
    }

    private static object Policy(int clientId, string name, object[] settings, int priority = 0, string target = "all", int[]? siteIds = null,
        int[]? agentIds = null, int[]? excluded = null) => new
    {
        clientId, name, description = "", enabled = true, priority, target, machineType = "all", siteIds = siteIds ?? [], agentIds = agentIds ?? [],
        excludedAgentIds = excluded ?? [], settings,
    };

    [Fact]
    public async Task ConfigPolicy_AppliesToTheClientMachines_ResolvesPriority_AndUndoesOnDelete()
    {
        var (admin, pk, agent) = await FakeAgentAsync("Cliente GPO", "windows", r => r.GetString("func") == "runscriptfull" ? PolicyReply(r) : null);
        await using var _ = agent;
        var clientId = await admin.GetFromJsonAsync<JsonElement>($"/api/agents/{pk}").ContinueWith(t => t.Result.GetProperty("clientId").GetInt32());
        var other = await NewSiteAsync("Outro cliente GPO");
        var fileId = await UploadPolicyImageAsync(admin, clientId);
        var options = await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/options?clientId={clientId}");
        Assert.Equal("Matriz", Assert.Single(options.GetProperty("sites").EnumerateArray()).GetProperty("name").GetString());
        Assert.Equal(pk, Assert.Single(options.GetProperty("agents").EnumerateArray()).GetProperty("id").GetInt32());

        // Validacoes: setor de outro cliente, alvo sem selecao, configuracao repetida, DWORD invalido, imagem de outro cliente.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/config-policies",
            Policy(clientId, "x", [], target: "selection", siteIds: [other.SiteId]))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/config-policies",
            Policy(clientId, "x", [], target: "selection"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/config-policies", Policy(clientId, "x",
            [new { type = "autorun", config = new { } }, new { type = "autorun", config = new { } }]))).StatusCode);
        var invalidDword = await admin.PostAsJsonAsync("/api/config-policies", Policy(clientId, "x",
            [new { type = "registry", config = new { hive = "HKLM", path = "SOFTWARE\\Empresa", name = "Valor", kind = "DWord", value = "-1" } }]));
        Assert.Equal(HttpStatusCode.BadRequest, invalidDword.StatusCode);
        Assert.Contains("settings[0].value", await invalidDword.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/config-policies", Policy(other.ClientId, "x",
            [new { type = "wallpaper", config = new { fileId, style = "fill" } }]))).StatusCode);

        var created = await admin.PostAsJsonAsync("/api/config-policies", Policy(clientId, "Padrao da empresa",
        [
            new { type = "wallpaper", config = (object)new { fileId, style = "fit" } },
            new { type = "registry", config = (object)new { hive = "HKLM", path = "SOFTWARE\\Empresa", name = "Ramal", kind = "String", value = "200" } },
            new { type = "userrestrictions", config = (object)new { controlPanel = true, cmd = false } },
        ]));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var policy = await created.Content.ReadFromJsonAsync<JsonElement>();
        var policyId = policy.GetProperty("id").GetInt32();
        Assert.Equal("logo.png", Assert.Single(policy.GetProperty("files").EnumerateArray()).GetProperty("fileName").GetString());

        await UntilAsync(async () =>
            (await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{policyId}/machines"))[0].GetProperty("status").GetString() == "ok");
        var sent = agent.Received.Last(r => r.GetString("func") == "runscriptfull");
        Assert.Equal("powershell", ((IReadOnlyDictionary<string, object?>)sent["payload"]!).GetString("shell"));
        Assert.False((bool)sent["run_as_user"]!);
        var plan = PlanOf(sent);
        var apply = plan["apply"]!.AsArray().Select(i => i!.AsObject()).ToList();
        Assert.Equal(["registry:HKLM\\software\\empresa\\ramal", "userrestrictions", "wallpaper"], apply.Select(i => i["key"]!.GetValue<string>()));
        var wallpaper = apply.Single(i => i["type"]!.GetValue<string>() == "wallpaper")["config"]!;
        Assert.Equal("fit", wallpaper["style"]!.GetValue<string>());
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Png1x1)), wallpaper["sha256"]!.GetValue<string>());
        var url = wallpaper["url"]!.GetValue<string>();
        Assert.StartsWith("https://rmm.exemplo.com/api/policy-files/", url, StringComparison.Ordinal);

        // A maquina baixa a imagem sem login, pelo token.
        using (var anonymous = fixture.NewClient())
        {
            var download = await anonymous.GetAsync(new Uri(url).PathAndQuery);
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            Assert.Equal(Png1x1, await download.Content.ReadAsByteArrayAsync());
            Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/api/policy-files/" + new string('a', 48))).StatusCode);
        }

        var machine = (await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{policyId}/machines"))[0];
        Assert.Equal(pk, machine.GetProperty("agentId").GetInt32());
        Assert.All(machine.GetProperty("settings").EnumerateArray(), s => Assert.Equal("applied", s.GetProperty("status").GetString()));
        var list = await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies?clientId={clientId}");
        var counts = Assert.Single(list.EnumerateArray()).GetProperty("machines");
        Assert.Equal(1, counts.GetProperty("total").GetInt32());
        Assert.Equal(1, counts.GetProperty("ok").GetInt32());

        // Sem mudanca, nada e reenviado antes do intervalo de reaplicacao.
        var sentBefore = agent.Received.Count(r => r.GetString("func") == "runscriptfull");
        await fixture.Services.GetRequiredService<ConfigPolicyReconciler>().RunOnceAsync(wait: true, CancellationToken.None);
        Assert.Equal(sentBefore, agent.Received.Count(r => r.GetString("func") == "runscriptfull"));

        // Politica de maior prioridade no mesmo valor de registro, so nesta maquina: vence; a outra aparece como sobreposta.
        var strong = await admin.PostAsJsonAsync("/api/config-policies", Policy(clientId, "Ramal da diretoria",
            [new { type = "registry", config = new { hive = "HKLM", path = "SOFTWARE\\Empresa", name = "Ramal", kind = "String", value = "300" } }],
            priority: 10, target: "selection", agentIds: [pk]));
        Assert.Equal(HttpStatusCode.Created, strong.StatusCode);
        var strongId = (await strong.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await UntilAsync(async () =>
            (await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{strongId}/machines"))[0].GetProperty("status").GetString() == "ok");
        var registry = PlanOf(agent.Received.Last(r => r.GetString("func") == "runscriptfull"))["apply"]!.AsArray()
            .Single(i => i!["type"]!.GetValue<string>() == "registry")!;
        Assert.Equal("300", registry["config"]!["value"]!.GetValue<string>());
        var overridden = (await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{policyId}/machines"))[0].GetProperty("settings")
            .EnumerateArray().Single(s => s.GetProperty("type").GetString() == "registry");
        Assert.Equal("overridden", overridden.GetProperty("status").GetString());
        Assert.Equal("Ramal da diretoria", overridden.GetProperty("policyName").GetString());

        // Excluida a politica, o papel de parede e as restricoes sao desfeitos; o registro continua pela outra politica.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/config-policies/{policyId}")).StatusCode);
        await UntilAsync(async () =>
            (await admin.GetFromJsonAsync<JsonElement>($"/api/agents/{pk}/config-policies")).GetProperty("status").GetString() == "ok");
        var undo = PlanOf(agent.Received.Last(r => r.GetString("func") == "runscriptfull"));
        Assert.Equal(["userrestrictions", "wallpaper"], undo["remove"]!.AsArray().Select(i => i!["key"]!.GetValue<string>()).Order());
        Assert.Equal(["registry:HKLM\\software\\empresa\\ramal"], undo["apply"]!.AsArray().Select(i => i!["key"]!.GetValue<string>()));
        var byAgent = await admin.GetFromJsonAsync<JsonElement>($"/api/agents/{pk}/config-policies");
        Assert.Equal("Ramal da diretoria", Assert.Single(byAgent.GetProperty("settings").EnumerateArray()).GetProperty("policyName").GetString());

        // "Aplicar agora" reenvia mesmo sem mudanca.
        var before = agent.Received.Count(r => r.GetString("func") == "runscriptfull");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/config-policies/{strongId}/apply", null)).StatusCode);
        await UntilAsync(() => Task.FromResult(agent.Received.Count(r => r.GetString("func") == "runscriptfull") > before));
    }

    [Fact]
    public async Task ConfigPolicy_ReportsScriptErrors_AndUnsupportedSettings()
    {
        var (admin, pk, agent) = await FakeAgentAsync("Cliente GPO erro", "windows", r =>
        {
            if (r.GetString("func") != "runscriptfull")
            {
                return null;
            }
            var json = JsonSerializer.Serialize(new
            {
                results = new object[]
                {
                    new { key = "lockscreen", status = "unsupported", message = "O Windows Home não aceita imagem da tela de bloqueio por política." },
                    new { key = "firewall", status = "error", message = "Acesso negado" },
                },
            });
            return new Dictionary<string, object?>
            {
                ["stdout"] = $"JSONB64:{Convert.ToBase64String(Encoding.UTF8.GetBytes(json))}\r\n", ["stderr"] = "", ["retcode"] = 1,
                ["execution_time"] = 1.0, ["id"] = 0,
            };
        });
        await using var _ = agent;
        var clientId = (await admin.GetFromJsonAsync<JsonElement>($"/api/agents/{pk}")).GetProperty("clientId").GetInt32();
        var fileId = await UploadPolicyImageAsync(admin, clientId);
        var created = await admin.PostAsJsonAsync("/api/config-policies", Policy(clientId, "Seguranca",
            [new { type = "lockscreen", config = (object)new { fileId } }, new { type = "firewall", config = (object)new { } }]));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var policyId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        await UntilAsync(async () =>
            (await admin.GetFromJsonAsync<JsonElement>($"/api/config-policies/{policyId}/machines"))[0].GetProperty("status").GetString() == "partial");
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var state = await scope.ServiceProvider.GetRequiredService<CybereyesDbContext>().AgentConfigStates.AsNoTracking().SingleAsync(s => s.AgentId == pk);
            Assert.Equal(1, state.Failures);
            Assert.Equal(string.Empty, state.AppliedHash);
            Assert.Null(state.LeaseUntil);
        }
        // Com falha, a maquina so tenta de novo depois da espera (5 min na primeira falha).
        var sent = agent.Received.Count(r => r.GetString("func") == "runscriptfull");
        await fixture.Services.GetRequiredService<ConfigPolicyReconciler>().RunOnceAsync(wait: true, CancellationToken.None);
        Assert.Equal(sent, agent.Received.Count(r => r.GetString("func") == "runscriptfull"));

        var machine = await admin.GetFromJsonAsync<JsonElement>($"/api/agents/{pk}/config-policies");
        var settings = machine.GetProperty("settings").EnumerateArray().ToDictionary(s => s.GetProperty("key").GetString()!);
        Assert.Equal("error", settings["firewall"].GetProperty("status").GetString());
        Assert.Equal("Acesso negado", settings["firewall"].GetProperty("message").GetString());
        Assert.Equal("unsupported", settings["lockscreen"].GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsync($"/api/agents/{pk}/config-policies/apply", null)).StatusCode);
        await UntilAsync(() => Task.FromResult(agent.Received.Count(r => r.GetString("func") == "runscriptfull") > sent));
    }

    [Fact]
    public void ConfigPolicy_TargetsSitesMachinesAndExclusions()
    {
        static ConfigPolicy P(string target, int[] sites, int[] agents, int[] excluded, string machineType = "all") => new()
        {
            Name = "p", ClientId = 1, Target = target, SiteIds = [.. sites], AgentIds = [.. agents], ExcludedAgentIds = [.. excluded], MachineType = machineType,
        };
        var recepcao = new ConfigTarget(10, 1, 100, MonitoringType.Workstation, "windows");
        var servidor = new ConfigTarget(11, 1, 101, MonitoringType.Server, "windows");
        var outroCliente = new ConfigTarget(12, 2, 200, MonitoringType.Workstation, "windows");

        Assert.True(ConfigSettings.Applies(P("all", [], [], []), recepcao));
        Assert.False(ConfigSettings.Applies(P("all", [], [], []), outroCliente));
        Assert.False(ConfigSettings.Applies(P("all", [], [], [10]), recepcao));
        Assert.True(ConfigSettings.Applies(P("selection", [100], [], []), recepcao));
        Assert.False(ConfigSettings.Applies(P("selection", [100], [], []), servidor));
        Assert.True(ConfigSettings.Applies(P("selection", [100], [11], []), servidor));
        Assert.False(ConfigSettings.Applies(P("all", [], [], [], "workstation"), servidor));
        Assert.True(ConfigSettings.Applies(P("all", [], [], [], "server"), servidor));
        var disabled = P("all", [], [], []);
        disabled.Enabled = false;
        Assert.False(ConfigSettings.Applies(disabled, recepcao));

        var (ok, field, error) = ConfigSettings.Validate("browser", new JsonObject { ["browsers"] = new JsonArray("edge"), ["homepage"] = "ftp://x" }, _ => true);
        Assert.Null(ok);
        Assert.Equal("homepage", field);
        Assert.NotNull(error);
        (ok, _, _) = ConfigSettings.Validate("timezone", new JsonObject { ["id"] = "E. South America Standard Time" }, _ => true);
        Assert.NotNull(ok);
        (ok, field, _) = ConfigSettings.Validate("shortcut", new JsonObject { ["name"] = "a/b", ["url"] = "https://x.com" }, _ => true);
        Assert.Equal("name", field);
        (ok, field, _) = ConfigSettings.Validate("registry",
            new JsonObject { ["hive"] = "HKLM", ["path"] = "HKLM\\SOFTWARE\\X", ["name"] = "v", ["kind"] = "String", ["value"] = "1" }, _ => true);
        Assert.Equal("path", field);
    }
}
