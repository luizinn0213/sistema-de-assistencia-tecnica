import { useId, useState } from 'react'
import { normalizar } from '../utils/texto'

interface Props {
    rotulo: string
    valor: string
    aoMudar: (valor: string) => void
    opcoes: string[]
    placeholder?: string
    obrigatorio?: boolean
    maxLength?: number
}

const LIMITE = 8

// Campo de texto livre com sugestões que filtram enquanto a pessoa digita.
export function CampoSugestao({ rotulo, valor, aoMudar, opcoes, placeholder, obrigatorio, maxLength }: Props) {
    const id = useId()
    const [aberto, setAberto] = useState(false)
    const [ativo, setAtivo] = useState(-1)

    const busca = normalizar(valor)
    const comeca = opcoes.filter(item => normalizar(item).startsWith(busca))
    const contem = opcoes.filter(item => !normalizar(item).startsWith(busca) && normalizar(item).includes(busca))
    const sugestoes = [...comeca, ...contem]
        .filter(item => normalizar(item) !== busca)
        .slice(0, LIMITE)
    const visivel = aberto && sugestoes.length > 0

    function escolher(item: string) {
        aoMudar(item)
        setAberto(false)
        setAtivo(-1)
    }

    function teclar(evento: React.KeyboardEvent<HTMLInputElement>) {
        if (evento.key === 'ArrowDown' && sugestoes.length > 0) {
            evento.preventDefault()
            setAberto(true)
            setAtivo(posicao => (posicao + 1) % sugestoes.length)
        } else if (evento.key === 'ArrowUp' && sugestoes.length > 0) {
            evento.preventDefault()
            setAtivo(posicao => (posicao <= 0 ? sugestoes.length - 1 : posicao - 1))
        } else if (evento.key === 'Enter' && visivel && ativo >= 0) {
            evento.preventDefault()
            escolher(sugestoes[ativo])
        } else if (evento.key === 'Escape') {
            setAberto(false)
        }
    }

    return (
        <label className="campo-sugestao">
            {rotulo}

            <input
                required={obrigatorio}
                role="combobox"
                aria-expanded={visivel}
                aria-controls={`${id}-lista`}
                aria-autocomplete="list"
                autoComplete="off"
                maxLength={maxLength}
                placeholder={placeholder}
                value={valor}
                onChange={evento => {
                    aoMudar(evento.target.value)
                    setAberto(true)
                    setAtivo(-1)
                }}
                onFocus={() => setAberto(true)}
                onBlur={() => setAberto(false)}
                onKeyDown={teclar}
            />

            {visivel && (
                <ul className="lista-sugestoes" id={`${id}-lista`} role="listbox">
                    {sugestoes.map((item, posicao) => (
                        <li
                            key={item}
                            role="option"
                            aria-selected={posicao === ativo}
                            className={posicao === ativo ? 'ativa' : ''}
                            onMouseDown={evento => {
                                evento.preventDefault()
                                escolher(item)
                            }}
                        >
                            {item}
                        </li>
                    ))}
                </ul>
            )}
        </label>
    )
}
