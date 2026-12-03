// Las pruebas toman "hoy" de la misma fuente que el sistema (hora de Costa Rica). Con DateTime.Today fallaban en GitHub,
// que corre en UTC: entre las 6 p. m. y la medianoche de Costa Rica allá ya es el día siguiente.
global using SIGRA.Abstracciones.Utilidades;
