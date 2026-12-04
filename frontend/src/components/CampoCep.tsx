import { useEffect, useRef, useState } from 'react'
import { buscarCep, formatarCep, somenteDigitos } from '../services/cepApi'
import type { EnderecoEncontrado } from '../services/cepApi'

interface Props {
    valor: string
    aoMudar: (valor: string) => void
    aoEncontrar: (endereco: EnderecoEncontrado) => void
}

// Campo de CEP com máscara. Ao completar 8 dígitos, busca o endereço e preenche os demais campos.
export function CampoCep({ valor, aoMudar, aoEncontrar }: Props) {
    const [aviso, setAviso] = useState('')
    const [buscando, setBuscando] = useState(false)
    const ultimoBuscado = useRef('')
    const encontrar = useRef(aoEncontrar)

    useEffect(() => {
        encontrar.current = aoEncontrar
    })

    useEffect(() => {
        const digitos = somenteDigitos(valor)
        if (digitos.length !== 8 || digitos === ultimoBuscado.current) return

        ultimoBuscado.current = digitos
        const controle = new AbortController()
        setBuscando(true)
        setAviso('')

        buscarCep(digitos, controle.signal)
            .then(endereco => {
                if (endereco) {
                    encontrar.current(endereco)
                } else {
                    setAviso('CEP não encontrado. Preencha o endereço manualmente.')
                }
            })
            .catch(() => {
                if (!controle.signal.aborted) {
                    setAviso('Não foi possível consultar o CEP agora. Preencha o endereço manualmente.')
                }
            })
            .finally(() => {
                if (!controle.signal.aborted) setBuscando(false)
            })

        return () => controle.abort()
    }, [valor])

    return (
        <label>
            CEP

            <input
                required
                inputMode="numeric"
                autoComplete="postal-code"
                placeholder="00000-000"
                maxLength={9}
                value={valor}
                onChange={evento => {
                    setAviso('')
                    aoMudar(formatarCep(evento.target.value))
                }}
            />

            {buscando && <small className="dica-campo" role="status">Buscando endereço...</small>}
            {aviso && <small className="dica-campo aviso" role="status">{aviso}</small>}
        </label>
    )
}
