namespace Cybereyes.Core.Rmm;

/// <summary>A quem a politica de configuracao se aplica dentro do cliente.</summary>
public static class ConfigPolicyTargets
{
    /// <summary>Todas as maquinas do cliente.</summary>
    public const string All = "all";

    /// <summary>So os setores (sites) e as maquinas escolhidos.</summary>
    public const string Selection = "selection";
}

/// <summary>Modo da politica: aplicar ou so auditar (mostra quem esta fora do padrao sem mudar a maquina).</summary>
public static class ConfigPolicyModes
{
    public const string Enforce = "enforce";
    public const string Audit = "audit";
}

/// <summary>Filtro por sistema (lido do sistema operacional informado pelo agente).</summary>
public static class ConfigOsFilters
{
    public const string All = "all";
    public const string Windows10 = "windows10";
    public const string Windows11 = "windows11";
    public const string Server = "server";
}

/// <summary>Filtro por tipo de equipamento (conferido na maquina, pelo gabinete e pela bateria).</summary>
public static class ConfigChassisFilters
{
    public const string All = "all";
    public const string Laptop = "laptop";
    public const string Desktop = "desktop";
}

/// <summary>Tipo de maquina que recebe a politica (o monitoring type do agente).</summary>
public static class ConfigPolicyMachineTypes
{
    public const string All = "all";
    public const string Workstation = "workstation";
    public const string Server = "server";
}

/// <summary>Situacao da aplicacao das politicas de configuracao numa maquina.</summary>
public static class ConfigStateStatus
{
    /// <summary>Ha mudanca a aplicar (maquina offline ou aguardando a vez).</summary>
    public const string Pending = "pending";

    /// <summary>Tudo aplicado e conferido.</summary>
    public const string Ok = "ok";

    /// <summary>Parte das configuracoes falhou ou nao e suportada nesta edicao do Windows.</summary>
    public const string Partial = "partial";

    /// <summary>O script nao rodou ou falhou por inteiro.</summary>
    public const string Error = "error";

    /// <summary>Nenhuma politica de configuracao vale para a maquina.</summary>
    public const string None = "none";

    /// <summary>So auditoria: alguma configuracao esta fora do padrao (nada foi mudado).</summary>
    public const string Noncompliant = "noncompliant";
}

/// <summary>
/// Politica de configuracao (como uma GPO): pertence a um cliente (ou a todos, quando global) e aplica configuracoes do Windows nas
/// maquinas, em todas ou nos setores e maquinas escolhidos. As configuracoes ficam em <see cref="Settings"/> (JSON: lista de
/// { id, type, config }).
/// </summary>
public sealed class ConfigPolicy
{
    public int Id { get; set; }

    /// <summary>Cliente da politica; nulo = politica global, para as maquinas de todos os clientes.</summary>
    public int? ClientId { get; set; }
    public required string Name { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;

    /// <summary>Aplicar ou so auditar (ver <see cref="ConfigPolicyModes"/>).</summary>
    public string Mode { get; set; } = ConfigPolicyModes.Audit;

    /// <summary>Quando duas politicas definem a mesma configuracao, vale a de maior prioridade (empate: a mais nova).</summary>
    public int Priority { get; set; }

    public string Target { get; set; } = ConfigPolicyTargets.All;
    public string MachineType { get; set; } = ConfigPolicyMachineTypes.All;
    public List<int> SiteIds { get; set; } = [];
    public List<int> AgentIds { get; set; } = [];

    /// <summary>JSON: maquinas que nao recebem a politica, [{ agentId, until (data, opcional), reason }]; vencida, a maquina volta.</summary>
    public string Exceptions { get; set; } = "[]";

    public string OsFilter { get; set; } = ConfigOsFilters.All;
    public string Chassis { get; set; } = ConfigChassisFilters.All;

    /// <summary>JSON: a quem valem as configuracoes de usuario, { mode: all | include | exclude, accounts: [], excludeAdmins }.</summary>
    public string UserFilter { get; set; } = "{}";

    /// <summary>JSON: janela para aplicar mudancas, { days: [0-6, domingo = 0], start: "HH:mm", end: "HH:mm" }; nulo = a qualquer hora.</summary>
    public string? Window { get; set; }

    /// <summary>Abre um alerta no agente quando alguma configuracao falha (ou, no modo auditar, fica fora do padrao).</summary>
    public bool AlertOnFailure { get; set; }

    public string Settings { get; set; } = "[]";
    public int Revision { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? UpdatedBy { get; set; }
}

/// <summary>Arquivo usado por uma configuracao (imagem do papel de parede ou da tela de bloqueio).</summary>
public sealed class ConfigPolicyFile
{
    public int Id { get; set; }

    /// <summary>Cliente dono do arquivo; nulo = arquivo de politica global.</summary>
    public int? ClientId { get; set; }

    /// <summary>Segredo do endereco de download usado pelo script na maquina (sem login).</summary>
    public required string Token { get; set; }

    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public required string Sha256 { get; set; }
    public long Size { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? UploadedBy { get; set; }
}

public sealed class ConfigPolicyFileData
{
    public int FileId { get; set; }
    public required byte[] Content { get; set; }
}

/// <summary>
/// Estado das politicas de configuracao numa maquina: o que deveria valer (hash), o que foi aplicado (lista usada para desfazer o
/// que sair das politicas) e o resultado de cada configuracao na ultima aplicacao.
/// </summary>
public sealed class AgentConfigState
{
    public int AgentId { get; set; }
    public string DesiredHash { get; set; } = string.Empty;
    public string AppliedHash { get; set; } = string.Empty;
    public string Status { get; set; } = ConfigStateStatus.Pending;

    /// <summary>JSON: configuracoes aplicadas com sucesso na ultima vez (chave, tipo e config).</summary>
    public string Applied { get; set; } = "[]";

    /// <summary>JSON: resultado por configuracao (chave, politica, situacao e mensagem).</summary>
    public string Results { get; set; } = "[]";

    public string? Error { get; set; }
    public int Failures { get; set; }
    public bool ForceApply { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset? LastAppliedAt { get; set; }

    /// <summary>Reserva da aplicacao (varias replicas da API): so quem pega a reserva fala com o agente.</summary>
    public DateTimeOffset? LeaseUntil { get; set; }
}
