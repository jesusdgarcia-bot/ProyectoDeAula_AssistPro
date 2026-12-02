CREATE OR REPLACE FUNCTION ASISTENCIA.FN_AUTORIZAR_MARCACION (
    p_usuario     IN NUMBER,
    p_empleado    IN NUMBER,
    p_rol         IN NUMBER,
    p_dispositivo IN NUMBER,
    p_estado      IN VARCHAR2
) RETURN NUMBER AUTHID DEFINER IS
    v_autorizado NUMBER;
BEGIN
    -- La transacción de la aplicación conserva los bloqueos hasta que termine la marcación.
    SELECT 1 INTO v_autorizado
    FROM ASISTENCIA.USUARIO u
    JOIN ASISTENCIA.EMPLEADO e ON e.ID_EMPLEADO = u.ID_EMPLEADO
    JOIN ASISTENCIA.DISPOSITIVO_BIOMETRICO d ON d.ID_DISPOSITIVO = p_dispositivo
    WHERE u.ID_USUARIO = p_usuario
      AND e.ID_EMPLEADO = p_empleado
      AND u.ID_ROL = p_rol
      AND u.ESTADO = p_estado
      AND e.ESTADO = p_estado
      AND d.ESTADO = p_estado
    FOR UPDATE OF u.ESTADO, e.ESTADO, d.ESTADO;

    RETURN v_autorizado;
EXCEPTION
    WHEN NO_DATA_FOUND THEN
        RETURN 0;
END FN_AUTORIZAR_MARCACION;
/

CREATE OR REPLACE FUNCTION ASISTENCIA.FN_HORA_COLOMBIA
RETURN DATE AUTHID DEFINER IS
    v_hora DATE;
BEGIN
    SELECT CAST(SYSTIMESTAMP AT TIME ZONE 'America/Bogota' AS DATE)
    INTO v_hora
    FROM DUAL;

    RETURN v_hora;
END FN_HORA_COLOMBIA;
/
