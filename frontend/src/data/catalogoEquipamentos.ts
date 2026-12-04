import { normalizar } from '../utils/texto'

// Lista curada de sugestões. Não é um cadastro oficial de produtos:
// o usuário pode digitar qualquer marca ou modelo que não esteja aqui.
export const CATALOGO: Record<string, Record<string, string[]>> = {
    Notebook: {
        Acer: ['Aspire 3', 'Aspire 5', 'Aspire 7', 'Nitro 5', 'Predator Helios 300', 'Swift 3', 'Swift Go 14', 'TravelMate P2', 'Chromebook 314'],
        Apple: ['MacBook Air M1', 'MacBook Air M2', 'MacBook Pro 14', 'MacBook Pro 16'],
        Asus: ['VivoBook 15', 'ZenBook 14', 'TUF Gaming F15', 'ROG Strix G15', 'Vivobook Go 15'],
        Dell: ['Inspiron 14', 'Inspiron 15', 'Vostro 3520', 'Latitude 5420', 'XPS 13', 'G15 Gaming'],
        HP: ['Pavilion 15', 'Victus 16', 'ProBook 450', 'Envy x360', '250 G8', '15-fd'],
        Lenovo: ['IdeaPad 3', 'IdeaPad Gaming 3', 'ThinkPad E14', 'ThinkPad T14', 'Legion 5', 'Yoga 7'],
        Positivo: ['Motion', 'Vision', 'Master'],
        Samsung: ['Galaxy Book2', 'Galaxy Book3', 'Galaxy Book4']
    },
    Smartphone: {
        Apple: ['iPhone 11', 'iPhone 12', 'iPhone 13', 'iPhone 14', 'iPhone 15'],
        Motorola: ['Moto E13', 'Moto G54', 'Moto G84', 'Edge 40'],
        Realme: ['C55', 'Note 50', '11'],
        Samsung: ['Galaxy A15', 'Galaxy A34', 'Galaxy A54', 'Galaxy M14', 'Galaxy S23', 'Galaxy S24'],
        Xiaomi: ['Redmi 12', 'Redmi Note 12', 'Poco X5', 'Mi 11']
    },
    Tablet: {
        Apple: ['iPad 9ª geração', 'iPad Air', 'iPad Pro 11'],
        Lenovo: ['Tab M10', 'Tab P11'],
        Samsung: ['Galaxy Tab A8', 'Galaxy Tab S9']
    },
    Impressora: {
        Brother: ['DCP-L2540DW', 'HL-1212W', 'DCP-T520W'],
        Canon: ['PIXMA G3110', 'PIXMA G3160', 'PIXMA MG2581S'],
        Epson: ['EcoTank L3150', 'EcoTank L3250', 'EcoTank L4260'],
        HP: ['DeskJet Ink Advantage 2774', 'Smart Tank 517', 'LaserJet Pro M15w']
    },
    Monitor: {
        AOC: ['24G2', '27G2'],
        Dell: ['P2422H', 'S2421H'],
        LG: ['24MP400', 'UltraGear 27GN60R'],
        Samsung: ['Odyssey G5', 'T350']
    }
}

function tipoDoCatalogo(tipo: string): string | undefined {
    const alvo = normalizar(tipo)
    return Object.keys(CATALOGO).find(item => normalizar(item) === alvo)
}

export function sugerirTipos(): string[] {
    return Object.keys(CATALOGO)
}

// Com o tipo conhecido, só as marcas desse tipo; sem tipo, todas as marcas.
export function sugerirMarcas(tipo: string): string[] {
    const encontrado = tipoDoCatalogo(tipo)
    const tipos = encontrado ? [encontrado] : Object.keys(CATALOGO)
    return [...new Set(tipos.flatMap(item => Object.keys(CATALOGO[item])))].sort()
}

// Modelos da marca informada (e do tipo, quando ele é conhecido).
export function sugerirModelos(tipo: string, marca: string): string[] {
    const alvo = normalizar(marca)
    if (!alvo) return []

    const encontrado = tipoDoCatalogo(tipo)
    const tipos = encontrado ? [encontrado] : Object.keys(CATALOGO)

    return tipos.flatMap(item =>
        Object.entries(CATALOGO[item])
            .filter(([nome]) => normalizar(nome) === alvo)
            .flatMap(([, modelos]) => modelos)
    )
}
