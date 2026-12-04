import { CampoSugestao } from './CampoSugestao'

const UFS = [
    'AC', 'AL', 'AP', 'AM', 'BA', 'CE', 'DF', 'ES', 'GO', 'MA', 'MT', 'MS', 'MG', 'PA',
    'PB', 'PR', 'PE', 'PI', 'RJ', 'RN', 'RS', 'RO', 'RR', 'SC', 'SP', 'SE', 'TO'
]

interface Props {
    valor: string
    aoMudar: (valor: string) => void
}

// UF com sugestões: aceita só a sigla de duas letras, em maiúsculas.
export function CampoEstado({ valor, aoMudar }: Props) {
    return (
        <CampoSugestao
            rotulo="Estado"
            obrigatorio
            placeholder="RJ"
            maxLength={2}
            valor={valor}
            aoMudar={texto => aoMudar(texto.toUpperCase().replace(/[^A-Z]/g, '').slice(0, 2))}
            opcoes={UFS}
        />
    )
}
