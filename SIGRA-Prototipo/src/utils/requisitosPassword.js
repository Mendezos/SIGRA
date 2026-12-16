// Requisitos de la política de seguridad (el servidor vuelve a validarlos).
export const REQUISITOS = [
    ["Al menos 8 caracteres", (p) => p.length >= 8],
    ["Una letra mayúscula", (p) => /[A-ZÁÉÍÓÚÑ]/.test(p)],
    ["Una letra minúscula", (p) => /[a-záéíóúñ]/.test(p)],
    ["Un número", (p) => /\d/.test(p)],
    ["Un carácter especial (por ejemplo: !@#$%)", (p) => /[^\p{L}\d]/u.test(p)],
];
