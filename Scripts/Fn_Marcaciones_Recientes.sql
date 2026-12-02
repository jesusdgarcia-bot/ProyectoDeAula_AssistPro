CREATE OR REPLACE FUNCTION ASISTENCIA.FN_MARCACIONES_RECIENTES (
    p_dias_anteriores IN NUMBER DEFAULT 7
) RETURN SYS_REFCURSOR IS
    v_hoy CONSTANT DATE := TRUNC(CAST(SYSTIMESTAMP AT TIME ZONE 'America/Bogota' AS DATE));
    v_resultado SYS_REFCURSOR;
BEGIN
    IF p_dias_anteriores IS NULL
       OR p_dias_anteriores < 0
       OR p_dias_anteriores <> TRUNC(p_dias_anteriores) THEN
        RAISE_APPLICATION_ERROR(-20001, 'Indique un numero entero mayor o igual a cero.');
    END IF;

    OPEN v_resultado FOR
        SELECT e.NOMBRES || ' ' || e.APELLIDOS AS EMPLEADO,
               r.FECHA,
               TO_CHAR(r.HORA, 'HH24:MI:SS') AS HORA,
               r.TIPO_MARCACION,
               r.METODO_VERIFICACION
        FROM ASISTENCIA.REGISTRO_ASISTENCIA r
        JOIN ASISTENCIA.EMPLEADO e
          ON e.ID_EMPLEADO = r.ID_EMPLEADO
        WHERE r.FECHA >= v_hoy - p_dias_anteriores
          AND r.FECHA < v_hoy + 1
        ORDER BY r.FECHA DESC, r.HORA DESC;

    RETURN v_resultado;
END FN_MARCACIONES_RECIENTES;
/
