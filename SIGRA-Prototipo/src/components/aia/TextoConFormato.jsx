/**
 * Muestra la respuesta del asistente con su formato: **negritas**, listas con viñetas (- o *) y listas numeradas.
 * Se arma con elementos de React (sin HTML crudo), así que un texto con etiquetas no puede inyectar nada en la página.
 */
function Negritas({ texto }) {
    const partes = texto.split(/(\*\*[^*]+\*\*)/g);
    return partes.map((p, i) =>
        p.startsWith("**") && p.endsWith("**") && p.length > 4
            ? <strong key={i} style={{ fontWeight: 600 }}>{p.slice(2, -2)}</strong>
            : p.replace(/\*\*/g, "")
    );
}

const VINETA = /^\s*[-*•]\s+(.*)$/;
const NUMERO = /^\s*(\d+)[.)]\s+(.*)$/;

export default function TextoConFormato({ texto = "" }) {
    const bloques = [];
    for (const linea of texto.split(/\r?\n/)) {
        const v = linea.match(VINETA);
        const n = !v && linea.match(NUMERO);
        const tipo = v ? "ul" : n ? "ol" : "p";
        const contenido = v ? v[1] : n ? n[2] : linea.replace(/^#+\s*/, "");
        const ultimo = bloques[bloques.length - 1];
        if ((tipo === "ul" || tipo === "ol") && ultimo?.tipo === tipo) ultimo.items.push(contenido);
        else bloques.push({ tipo, items: [contenido] });
    }

    return bloques.map((b, i) => {
        if (b.tipo === "ul" || b.tipo === "ol") {
            const Lista = b.tipo;
            return (
                <Lista key={i} className={`${b.tipo === "ul" ? "list-disc" : "list-decimal"} pl-5 my-1 space-y-0.5`}>
                    {b.items.map((item, j) => <li key={j}><Negritas texto={item} /></li>)}
                </Lista>
            );
        }
        const linea = b.items[0];
        return linea.trim() === "" ? <div key={i} className="h-2" aria-hidden="true" /> : <p key={i}><Negritas texto={linea} /></p>;
    });
}
