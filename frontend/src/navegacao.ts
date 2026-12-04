import type { SessaoUsuario } from './types/Sessao'

export type Pagina =
    | 'tecnicos'
    | 'matching'
    | 'solicitacoes-tecnico'
    | 'cadastro-tecnico'
    | 'perfil-tecnico'
    | 'especialidades'
    | 'cadastro-cliente'
    | 'equipamentos'
    | 'login'
    | 'perfil-cliente'
    | 'nova-solicitacao'
    | 'minhas-solicitacoes'
    | 'diagnosticos'
    | 'orcamentos'
    | 'execucao-avaliacao'
    | 'trocar-senha'

export interface ItemMenu {
    pagina: Pagina
    rotulo: string
}

const ITENS: Record<Pagina, string> = {
    login: 'Entrar',
    'cadastro-cliente': 'Criar conta de cliente',
    'cadastro-tecnico': 'Cadastrar técnico',
    tecnicos: 'Buscar técnicos',
    matching: 'Escolher técnico',
    equipamentos: 'Meus equipamentos',
    'nova-solicitacao': 'Nova solicitação',
    'minhas-solicitacoes': 'Minhas solicitações',
    'solicitacoes-tecnico': 'Solicitações',
    diagnosticos: 'Diagnósticos',
    orcamentos: 'Orçamentos',
    'execucao-avaliacao': 'Execução e avaliação',
    especialidades: 'Especialidades',
    'perfil-tecnico': 'Perfil técnico',
    'perfil-cliente': 'Meu perfil',
    'trocar-senha': 'Trocar senha'
}

// Páginas liberadas por perfil, na ordem em que aparecem no menu.
const VISITANTE: Pagina[] = ['login', 'cadastro-cliente', 'cadastro-tecnico']

const CLIENTE: Pagina[] = [
    'tecnicos',
    'equipamentos',
    'nova-solicitacao',
    'minhas-solicitacoes',
    'matching',
    'orcamentos',
    'execucao-avaliacao',
    'perfil-cliente',
    'trocar-senha'
]

const TECNICO: Pagina[] = [
    'solicitacoes-tecnico',
    'diagnosticos',
    'orcamentos',
    'execucao-avaliacao',
    'especialidades',
    'perfil-tecnico',
    'trocar-senha'
]

export function paginasPermitidas(sessao: SessaoUsuario | null): Pagina[] {
    if (!sessao) return VISITANTE
    if (sessao.tipo === 'Cliente') return CLIENTE
    if (sessao.tipo === 'Tecnico') return TECNICO
    return ['trocar-senha']
}

export function paginaInicial(sessao: SessaoUsuario | null): Pagina {
    if (!sessao) return 'login'
    if (sessao.tipo === 'Cliente') return 'minhas-solicitacoes'
    if (sessao.tipo === 'Tecnico') return 'solicitacoes-tecnico'
    return 'trocar-senha'
}

export function podeAcessar(sessao: SessaoUsuario | null, pagina: Pagina): boolean {
    return paginasPermitidas(sessao).includes(pagina)
}

// Itens exibidos na barra de navegação (o perfil do cliente é aberto pelo avatar).
export function itensDoMenu(sessao: SessaoUsuario | null): ItemMenu[] {
    return paginasPermitidas(sessao)
        .filter(pagina => pagina !== 'perfil-cliente')
        .map(pagina => ({ pagina, rotulo: ITENS[pagina] }))
}
