import { Component } from "react";
import { AlertTriangle, Home, RotateCcw } from "lucide-react";
import { Button } from "./ui";
import { COLORS } from "./uiTheme";

/**
 * Si una pantalla falla al dibujarse, muestra un aviso con opciones para seguir en lugar de dejar la página en blanco.
 * Cambiar la propiedad "clave" (por ejemplo, al abrir otro módulo) borra el error.
 */
export default class LimiteErrores extends Component {
    constructor(props) {
        super(props);
        this.state = { error: null, clave: props.clave };
    }

    static getDerivedStateFromError(error) {
        return { error };
    }

    static getDerivedStateFromProps(props, state) {
        return props.clave !== state.clave ? { error: null, clave: props.clave } : null;
    }

    componentDidCatch(error, info) {
        console.error("Error al mostrar la pantalla", error, info?.componentStack);
    }

    render() {
        if (!this.state.error) return this.props.children;
        return (
            <main className="flex-1 min-w-0 overflow-y-auto">
                <div role="alert" className="max-w-xl mx-auto px-5 pt-28 md:pt-24 pb-28 text-center">
                    <div className="mx-auto mb-6 w-16 h-16 rounded-2xl flex items-center justify-center" style={{ backgroundColor: "#FFF4E5" }} aria-hidden="true">
                        <AlertTriangle size={30} color="#B54708" />
                    </div>
                    <h1 className="text-2xl md:text-3xl outline-none" style={{ color: COLORS.charcoal, fontWeight: 700 }}>
                        No se pudo mostrar esta pantalla
                    </h1>
                    <p className="text-sm mt-3" style={{ color: COLORS.muted }}>
                        Ocurrió un problema al cargar la información. Sus datos guardados no se perdieron.
                        Intente recargar la página; si el problema continúa, avise al administrador del sistema.
                    </p>
                    <div className="mt-8 flex flex-wrap justify-center gap-3">
                        <Button onClick={() => window.location.reload()}>
                            <span className="inline-flex items-center gap-2"><RotateCcw size={15} /> Recargar</span>
                        </Button>
                        <Button variant="primary" onClick={() => { window.location.assign("/"); }}>
                            <span className="inline-flex items-center gap-2"><Home size={15} /> Volver al inicio</span>
                        </Button>
                    </div>
                </div>
            </main>
        );
    }
}
