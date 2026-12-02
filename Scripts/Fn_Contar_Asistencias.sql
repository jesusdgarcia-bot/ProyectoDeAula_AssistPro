-- Instalar por separado de la carga de datos de prueba. Oracle confirma la transacción al crear la función.
CREATE OR REPLACE FUNCTION ASISTENCIA.CONTAR_ASISTENCIAS (
    p_id_empleado IN NUMBER
) RETURN NUMBER IS
    v_total NUMBER;
BEGIN
    SELECT COUNT(*)
    INTO v_total
    FROM ASISTENCIA.REGISTRO_ASISTENCIA
    WHERE ID_EMPLEADO = p_id_empleado;

    RETURN v_total;
END CONTAR_ASISTENCIAS;
/
