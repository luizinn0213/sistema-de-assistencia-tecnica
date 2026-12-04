export interface EnderecoEncontrado {
    logradouro: string
    bairro: string
    cidade: string
    estado: string
}

export function somenteDigitos(valor: string): string {
    return valor.replace(/\D/g, '')
}

// Máscara 00000-000
export function formatarCep(valor: string): string {
    const digitos = somenteDigitos(valor).slice(0, 8)
    return digitos.length > 5 ? `${digitos.slice(0, 5)}-${digitos.slice(5)}` : digitos
}

// Consulta o ViaCEP (serviço público). Devolve null quando o CEP não existe.
export async function buscarCep(cep: string, sinal?: AbortSignal): Promise<EnderecoEncontrado | null> {
    const digitos = somenteDigitos(cep)
    if (digitos.length !== 8) return null

    const resposta = await fetch(`https://viacep.com.br/ws/${digitos}/json/`, { signal: sinal })
    if (!resposta.ok) throw new Error('Não foi possível consultar o CEP.')

    const dados = await resposta.json() as {
        erro?: boolean | string
        logradouro?: string
        bairro?: string
        localidade?: string
        uf?: string
    }
    if (dados.erro) return null

    return {
        logradouro: dados.logradouro ?? '',
        bairro: dados.bairro ?? '',
        cidade: dados.localidade ?? '',
        estado: (dados.uf ?? '').toUpperCase()
    }
}
