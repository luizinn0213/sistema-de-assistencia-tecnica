// Textos legíveis para os valores de enumeração devolvidos pela API.
const ROTULOS: Record<string, string> = {
    // Solicitação
    Aberta: 'Aberta',
    AguardandoTecnico: 'Aguardando técnico',
    EmDiagnostico: 'Em diagnóstico',
    OrcamentoEnviado: 'Orçamento enviado',
    OrcamentoAprovado: 'Orçamento aprovado',
    EmExecucao: 'Em execução',
    Concluida: 'Concluída',
    Cancelada: 'Cancelada',
    // Diagnóstico
    EmElaboracao: 'Em elaboração',
    Concluido: 'Concluído',
    // Orçamento
    Enviado: 'Enviado',
    Aprovado: 'Aprovado',
    Rejeitado: 'Rejeitado',
    Cancelado: 'Cancelado',
    // Seleção de técnico
    AguardandoResposta: 'Aguardando resposta',
    Aceita: 'Aceita',
    Recusada: 'Recusada',
    // Execução
    AguardandoInicio: 'Aguardando início',
    EmAndamento: 'Em andamento',
    // Item de orçamento
    Peca: 'Peça',
    Servico: 'Serviço'
}

export function rotulo(valor: string): string {
    return ROTULOS[valor] ?? valor
}
