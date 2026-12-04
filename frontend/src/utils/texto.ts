// Normaliza texto para comparação: sem acentos, sem espaços nas pontas e em minúsculas.
export function normalizar(texto: string): string {
    return texto
        .normalize('NFD')
        .replace(/[̀-ͯ]/g, '')
        .trim()
        .toLowerCase()
}
