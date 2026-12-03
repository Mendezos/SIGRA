import { useState } from "react";
import { Paginacion } from "../ui";
import { COLORS } from "../uiTheme";

// Tabla de un informe tal como saldrá en el documento.
export default function VistaInforme({ tabla }) {
    const [pagina, setPagina] = useState(1);
    const [tamano, setTamano] = useState(25);
    const visibles = tabla.filas.slice((pagina - 1) * tamano, pagina * tamano);
    return (
        <>
            <div className="overflow-x-auto rounded-xl" style={{ border: `1px solid ${COLORS.border}` }}>
                <table className="w-full text-sm">
                    <thead>
                        <tr className="text-left" style={{ backgroundColor: COLORS.greenTint }}>
                            {tabla.columnas.map((c) => <th key={c} scope="col" className="px-3 py-2 text-xs">{c}</th>)}
                        </tr>
                    </thead>
                    <tbody>
                        {visibles.map((fila, i) => (
                            <tr key={i} style={{ borderTop: `1px solid ${COLORS.border}`, color: COLORS.charcoal }}>
                                {fila.map((valor, j) => <td key={j} className="px-3 py-2 align-top">{valor}</td>)}
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            <Paginacion total={tabla.filas.length} page={pagina} pageSize={tamano} sizes={[25, 50, 100]} itemLabel="filas" onPageChange={setPagina} onPageSizeChange={(n) => { setTamano(n); setPagina(1); }} />
        </>
    );
}
