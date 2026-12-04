import { encerrarSessao } from '../services/authApi'
import { itensDoMenu, paginaInicial } from '../navegacao'
import type { Pagina } from '../navegacao'
import type { SessaoUsuario } from '../types/Sessao'

export type { Pagina }

interface HeaderProps {
    paginaAtual: Pagina
    sessao: SessaoUsuario | null
    aoNavegar: (pagina: Pagina) => void
}

export function Header({
    paginaAtual,
    sessao,
    aoNavegar
}: HeaderProps) {
    const iniciais = sessao
        ? sessao.nome
              .split(' ')
              .filter(Boolean)
              .slice(0, 2)
              .map((parte) => parte.charAt(0))
              .join('')
              .toUpperCase()
        : 'EN'

    function abrirPerfil() {
        if (sessao?.tipo === 'Tecnico') {
            aoNavegar('perfil-tecnico')
        } else if (sessao?.clienteId) {
            aoNavegar('perfil-cliente')
        } else {
            aoNavegar('login')
        }
    }

    function sair() {
        void encerrarSessao()
            .catch(() => {})
            .finally(() => window.location.reload())
    }

    return (
        <header className="barra-superior">
            <button
                className="logo"
                type="button"
                onClick={() => aoNavegar(paginaInicial(sessao))}
            >
                <span>NG</span>
                OS NARGGETS
            </button>

            <nav className="menu-principal" aria-label="Menu principal">
                {itensDoMenu(sessao).map(item => (
                    <button
                        key={item.pagina}
                        className={paginaAtual === item.pagina ? 'ativo' : ''}
                        type="button"
                        onClick={() => aoNavegar(item.pagina)}
                    >
                        {item.rotulo}
                    </button>
                ))}

                {sessao && (
                    <button type="button" onClick={sair}>
                        Sair da conta
                    </button>
                )}
            </nav>

            <button
                className={
                    paginaAtual === 'login' ||
                    paginaAtual === 'perfil-cliente' ||
                    paginaAtual === 'perfil-tecnico'
                        ? 'botao-perfil ativo'
                        : 'botao-perfil'
                }
                type="button"
                title={sessao ? 'Meu perfil' : 'Entrar no sistema'}
                onClick={abrirPerfil}
            >
                {iniciais}
            </button>
        </header>
    )
}
