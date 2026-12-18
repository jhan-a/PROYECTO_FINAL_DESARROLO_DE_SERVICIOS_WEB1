/* =====================================================================
   DATOS DE PRUEBA - Taller Mecánico (ProyectoFinalDSW1)
   Base de datos: bd_proyecto (SQL Server LocalDB)

   Deja cada tabla con 20 registros, 1 administrador y 13 mecánicos:
     Usuarios (mecánicos), Clientes, Servicios, Repuestos, Vehículos,
     Órdenes de trabajo (con sus detalles), Mensajes de las órdenes y
     Mensajes directos administrador - cliente.

   Cómo se usa:
     La aplicación ejecuta este script sola al iniciar (DbInitializer), después de
     aplicar las migraciones, cuando appsettings.json tiene "DatosPrueba": "Cargar": true.
     Para no cargar los datos, pon "Cargar": false.
     También se puede ejecutar a mano en el Explorador de objetos de SQL Server de
     Visual Studio (base bd_proyecto).

   Se puede ejecutar muchas veces: solo agrega lo que falta, no duplica ni borra.
   Todo corre dentro de una transacción: si algo falla no queda nada a medias.
   Contraseña de los mecánicos de prueba: Mecanico#2026
   ===================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Minimo int = 20;
DECLARE @TotalMecanicos int = 13;
DECLARE @Faltan int;

-- ---------------------------------------------------------------- 0. Limpieza de datos de más
-- Si la base quedó con los datos de la versión anterior (70 por tabla), se quita ese exceso
-- y se vuelve a cargar solo con 20. Se conservan el administrador, el mecánico demo,
-- los 4 servicios y los 4 repuestos iniciales y el cliente de prueba del WhatsApp (DNI 00000000).
IF (SELECT COUNT(*) FROM Clientes) > 25 OR (SELECT COUNT(*) FROM Vehiculos) > 25
   OR (SELECT COUNT(*) FROM OrdenesTrabajo) > 25 OR (SELECT COUNT(*) FROM Servicios) > 25
   OR (SELECT COUNT(*) FROM Repuestos) > 25
BEGIN
    DELETE FROM MensajesDirectos;
    DELETE FROM MensajesChat;
    DELETE FROM DetallesOrden;
    DELETE FROM OrdenesTrabajo;
    DELETE FROM Vehiculos;
    DELETE FROM Clientes WHERE Dni <> '00000000';
    DELETE FROM Servicios WHERE Nombre NOT IN (N'Cambio de aceite', N'Alineamiento y balanceo', N'Revisión de frenos', N'Diagnóstico computarizado');
    DELETE FROM Repuestos WHERE Nombre NOT IN (N'Filtro de aceite', N'Pastillas de freno', N'Batería 12V', N'Bujía');
    UPDATE Repuestos SET Stock = CASE Nombre
        WHEN N'Filtro de aceite' THEN 20 WHEN N'Pastillas de freno' THEN 12
        WHEN N'Batería 12V' THEN 6 WHEN N'Bujía' THEN 40 ELSE Stock END;
    DELETE FROM Usuarios WHERE Rol = 2 AND Correo <> 'mecanico@taller.com';
END;

-- ---------------------------------------------------------------- 1. Mecánicos (13 en total)
SET @Faltan = @TotalMecanicos - (SELECT COUNT(*) FROM Usuarios WHERE Rol = 2);
IF @Faltan > 0
BEGIN
    INSERT INTO Usuarios (Nombre, Correo, ClaveHash, Rol, Activo, IntentosFallidos, BloqueadoHasta, FechaRegistro)
    SELECT TOP (@Faltan) v.Nombre, v.Correo, v.ClaveHash, 2, 1, 0, NULL, DATEADD(DAY, -v.Dias, GETDATE())
    FROM (VALUES
        (1, N'Carlos Ramírez Soto', N'carlos.ramirez@taller.com', N'PBKDF2$210000$PKM0ctf74XoBKTiTMuYF+w==$5rEkYNuD6Fbt637A5caO/e4uX+HQ/L3DQ9mY1NM2Zdg=', 377),
        (2, N'Luis Torres Vega', N'luis.torres@taller.com', N'PBKDF2$210000$oGvLgLK2wCeuLZWT6kieDA==$bM5WB+ZMppjyTxhjuJNuth/766A9gu6QZJJJ6i92tGE=', 393),
        (3, N'Miguel Castillo Rojas', N'miguel.castillo@taller.com', N'PBKDF2$210000$vLrs2C7M/zvZ+8uE1/UMcg==$LkV//5DKZnRYfnBsCFvNkM+qc4B4ch3uXG9EHrvdNQc=', 96),
        (4, N'José Herrera Paredes', N'jose.herrera@taller.com', N'PBKDF2$210000$GTTb8Ej2dT7p8IDNnfXN3Q==$vX3qWwy8ay+WitzTyHagbQVdXviUMtoFyTSq5w8t4Ik=', 133),
        (5, N'Jorge Quispe Mamani', N'jorge.quispe@taller.com', N'PBKDF2$210000$lokEEEzq+rhmhfju/t4RlA==$y6ftLd+fHBjUgT0QCKnPMkGwVnudQMalD2fwOnh7DYY=', 192),
        (6, N'Pedro Salazar Díaz', N'pedro.salazar@taller.com', N'PBKDF2$210000$6jLghOdd2fUgiP+9MWPSSg==$M5PTXF7XClfpTezyIp/1pG9cMEh43LryNyF2sw/uoSc=', 260),
        (7, N'Raúl Mendoza Flores', N'raul.mendoza@taller.com', N'PBKDF2$210000$By8A5yplfj0WibZPAqD7RQ==$sWCtJaZ2ZSk1rSPXHPWG7bIR1OW+uaCnWE6WAEcEaPQ=', 309),
        (8, N'Víctor Chávez Luna', N'victor.chavez@taller.com', N'PBKDF2$210000$cvJDlCvVUUWc0sdMZMAHNg==$+Mu/GvQf9PNAU6Qt9WYFSPnz7Y6uICokCZOtcLdYgYk=', 229),
        (9, N'Andrés Campos Ruiz', N'andres.campos@taller.com', N'PBKDF2$210000$JRqxtA0N86eb5qY+/u5XTg==$DfXdDssaY6Cvh2+6+vxQ9QAp49Mk/Y41NPVhIquQKjc=', 332),
        (10, N'Diego Vargas Ponce', N'diego.vargas@taller.com', N'PBKDF2$210000$ad6s6ncjzBFkWBcY52D3Cg==$l7cDfW0jy/VqJSGPIMHhzRnWFr7mguX99gmnCTf9wZo=', 96),
        (11, N'Fernando Rivera León', N'fernando.rivera@taller.com', N'PBKDF2$210000$b0ZSX8eL2dQoxJxfsFmG7Q==$FvQ0NHIK4j05KAiwwgQkGBIDJ2KDCI8+Xmi+Bzk4GJQ=', 284),
        (12, N'Walter Guzmán Cano', N'walter.guzman@taller.com', N'PBKDF2$210000$1JPvWqb24z2MMG12Ai/oqQ==$IJrb4S6nXQzBAMAE4v3Q/HQpcdJHJqqjpA2td/NlywE=', 238)
    ) AS v(Orden, Nombre, Correo, ClaveHash, Dias)
    WHERE NOT EXISTS (SELECT 1 FROM Usuarios u WHERE u.Correo = v.Correo)
    ORDER BY v.Orden;
END;

-- ---------------------------------------------------------------- 2. Clientes (20)
SET @Faltan = @Minimo - (SELECT COUNT(*) FROM Clientes);
IF @Faltan > 0
BEGIN
    INSERT INTO Clientes (Nombre, Dni, Telefono, Correo, Activo, TokenChat)
    SELECT TOP (@Faltan) v.Nombre, v.Dni, v.Telefono, v.Correo, 1, NEWID()
    FROM (VALUES
        (1, N'Carlos García Rivera', N'34488220', N'957204606', N'carlos.garcia1@correo.com'),
        (2, N'Raúl Valdez Ruiz', N'39063835', N'984598180', N'raul.valdez2@correo.com'),
        (3, N'Paola Ponce Cárdenas', N'38780985', N'945983867', N'paola.ponce3@correo.com'),
        (4, N'Pedro Luna Mendoza', N'27799708', N'968526026', N'pedro.luna4@correo.com'),
        (5, N'Pedro Herrera García', N'32988153', N'934896742', N'pedro.herrera5@correo.com'),
        (6, N'Milagros Cano Ruiz', N'24270032', N'988934594', N'milagros.cano6@correo.com'),
        (7, N'Manuel Cano Rivera', N'18578530', N'945011808', N'manuel.cano7@correo.com'),
        (8, N'Miguel Ramírez Pérez', N'44376392', N'944499597', N'miguel.ramirez8@correo.com'),
        (9, N'Juan Herrera Mendoza', N'65637040', N'941571416', N'juan.herrera9@correo.com'),
        (10, N'Sergio Chávez Mendoza', N'13084015', N'985320070', N'sergio.chavez10@correo.com'),
        (11, N'María Morales Cruz', N'57017385', N'993983744', N'maria.morales11@correo.com'),
        (12, N'Patricia Cano Cruz', N'15101730', N'938942204', N'patricia.cano12@correo.com'),
        (13, N'Elena Chávez Rodríguez', N'72098495', N'977278217', N'elena.chavez13@correo.com'),
        (14, N'Lucía Ponce García', N'43766169', N'917735063', N'lucia.ponce14@correo.com'),
        (15, N'Carlos Ponce Sánchez', N'68618432', N'948863507', N'carlos.ponce15@correo.com'),
        (16, N'Sergio Pérez Cano', N'26416872', N'988598717', N'sergio.perez16@correo.com'),
        (17, N'Diana Sánchez Flores', N'12720605', N'985277736', N'diana.sanchez17@correo.com'),
        (18, N'Raúl Rivera Valdez', N'17535674', N'926466530', N'raul.rivera18@correo.com'),
        (19, N'Luis Campos Vásquez', N'25875669', N'957518531', N'luis.campos19@correo.com'),
        (20, N'Carlos Gómez Huamán', N'50566123', N'926951405', N'carlos.gomez20@correo.com')
    ) AS v(Orden, Nombre, Dni, Telefono, Correo)
    WHERE NOT EXISTS (SELECT 1 FROM Clientes c WHERE c.Dni = v.Dni)
    ORDER BY v.Orden;
END;

-- ---------------------------------------------------------------- 3. Servicios (20)
SET @Faltan = @Minimo - (SELECT COUNT(*) FROM Servicios);
IF @Faltan > 0
BEGIN
    INSERT INTO Servicios (Nombre, Descripcion, Precio, Activo)
    SELECT TOP (@Faltan) v.Nombre, N'Servicio de taller: ' + LOWER(v.Nombre) + N'.', v.Precio, 1
    FROM (VALUES
        (1, N'Cambio de aceite', 260.00),
        (2, N'Alineamiento y balanceo', 300.00),
        (3, N'Revisión de frenos', 280.00),
        (4, N'Diagnóstico computarizado', 280.00),
        (5, N'Cambio de filtro de aire', 190.00),
        (6, N'Cambio de filtro de combustible', 530.00),
        (7, N'Cambio de filtro de cabina', 300.00),
        (8, N'Cambio de pastillas de freno', 460.00),
        (9, N'Cambio de discos de freno', 180.00),
        (10, N'Rectificado de discos', 530.00),
        (11, N'Cambio de líquido de frenos', 120.00),
        (12, N'Cambio de refrigerante', 150.00),
        (13, N'Limpieza del radiador', 380.00),
        (14, N'Cambio de bujías', 50.00),
        (15, N'Cambio de cables de bujía', 460.00),
        (16, N'Afinamiento de motor', 490.00),
        (17, N'Limpieza de inyectores', 380.00),
        (18, N'Limpieza de cuerpo de aceleración', 470.00),
        (19, N'Cambio de faja de distribución', 390.00),
        (20, N'Cambio de faja de accesorios', 290.00)
    ) AS v(Orden, Nombre, Precio)
    WHERE NOT EXISTS (SELECT 1 FROM Servicios s WHERE s.Nombre = v.Nombre)
    ORDER BY v.Orden;
END;

-- ---------------------------------------------------------------- 4. Repuestos (20)
-- El stock inicial es el de antes de las órdenes; la sección 7 lo descuenta según lo usado.
SET @Faltan = @Minimo - (SELECT COUNT(*) FROM Repuestos);
IF @Faltan > 0
BEGIN
    INSERT INTO Repuestos (Nombre, Precio, Stock, StockMinimo, Activo)
    SELECT TOP (@Faltan) v.Nombre, v.Precio, v.Stock, v.StockMinimo, 1
    FROM (VALUES
        (1, N'Filtro de aceite', 328.00, 34, 5),
        (2, N'Pastillas de freno', 28.00, 37, 3),
        (3, N'Batería 12V', 698.00, 46, 10),
        (4, N'Bujía', 338.00, 28, 8),
        (5, N'Filtro de aire', 808.00, 73, 4),
        (6, N'Filtro de combustible', 228.00, 61, 3),
        (7, N'Filtro de cabina', 658.00, 41, 7),
        (8, N'Discos de freno', 818.00, 23, 8),
        (9, N'Zapatas de freno', 848.00, 3, 3),
        (10, N'Líquido de frenos 1L', 318.00, 23, 10),
        (11, N'Aceite de motor 5W-30 1L', 288.00, 79, 5),
        (12, N'Aceite de motor 10W-40 1L', 518.00, 80, 8),
        (13, N'Aceite de caja ATF 1L', 298.00, 41, 7),
        (14, N'Refrigerante 1 galón', 258.00, 42, 8),
        (15, N'Faja de distribución', 588.00, 55, 10),
        (16, N'Faja de accesorios', 608.00, 32, 7),
        (17, N'Bomba de agua', 208.00, 29, 9),
        (18, N'Termostato', 628.00, 3, 3),
        (19, N'Radiador', 458.00, 70, 9),
        (20, N'Manguera de radiador', 48.00, 25, 5)
    ) AS v(Orden, Nombre, Precio, Stock, StockMinimo)
    WHERE NOT EXISTS (SELECT 1 FROM Repuestos r WHERE r.Nombre = v.Nombre)
    ORDER BY v.Orden;
END;

-- ---------------------------------------------------------------- 5. Vehículos (20)
-- Cada vehículo se reparte entre los primeros 16 clientes activos (algunos clientes quedan con 2).
SET @Faltan = @Minimo - (SELECT COUNT(*) FROM Vehiculos);
IF @Faltan > 0 AND EXISTS (SELECT 1 FROM Clientes WHERE Activo = 1)
BEGIN
    DECLARE @Duenos int = (SELECT CASE WHEN COUNT(*) < 16 THEN COUNT(*) ELSE 16 END FROM Clientes WHERE Activo = 1);

    WITH Duenos AS (
        SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) - 1 AS Pos FROM Clientes WHERE Activo = 1
    )
    INSERT INTO Vehiculos (Placa, Marca, Modelo, Anio, Kilometraje, ClienteId)
    SELECT TOP (@Faltan) v.Placa, v.Marca, v.Modelo, v.Anio, v.Kilometraje, d.Id
    FROM (VALUES
        (0, N'MPX421', N'Peugeot', N'208', 2004, 144831),
        (1, N'JYM906', N'Nissan', N'Frontier', 2021, 140422),
        (2, N'HWF126', N'Nissan', N'Sentra', 2021, 73535),
        (3, N'MCY324', N'Kia', N'Picanto', 2021, 79862),
        (4, N'PGR309', N'Honda', N'Civic', 2019, 115795),
        (5, N'PXH802', N'Nissan', N'Sentra', 2021, 42944),
        (6, N'HBF805', N'Toyota', N'Hilux', 2015, 84337),
        (7, N'JXG993', N'Hyundai', N'Accent', 2007, 90535),
        (8, N'VFD649', N'Kia', N'Picanto', 2024, 35814),
        (9, N'PVV188', N'Kia', N'Rio', 2015, 184184),
        (10, N'TYP111', N'Ford', N'Ranger', 2019, 208937),
        (11, N'MLK256', N'Suzuki', N'Swift', 2021, 91956),
        (12, N'NVR523', N'Ford', N'Ranger', 2018, 62716),
        (13, N'PPS963', N'Hyundai', N'Accent', 2018, 199780),
        (14, N'YGS451', N'Nissan', N'Sentra', 2012, 121509),
        (15, N'LGX435', N'Hyundai', N'Accent', 2021, 207485),
        (16, N'FLM976', N'Nissan', N'Frontier', 2004, 149109),
        (17, N'NSN178', N'Suzuki', N'Swift', 2010, 116263),
        (18, N'PNC620', N'Kia', N'Sportage', 2021, 188944),
        (19, N'LGN996', N'Ford', N'EcoSport', 2019, 131593)
    ) AS v(Seq, Placa, Marca, Modelo, Anio, Kilometraje)
    JOIN Duenos d ON d.Pos = v.Seq % @Duenos
    WHERE NOT EXISTS (SELECT 1 FROM Vehiculos x WHERE x.Placa = v.Placa)
    ORDER BY v.Seq;
END;

-- ---------------------------------------------------------------- 6. Órdenes de trabajo (20) y sus detalles
-- 20% pendientes, 30% en reparación, 20% terminadas y 30% entregadas. Una orden por vehículo.
SET @Faltan = @Minimo - (SELECT COUNT(*) FROM OrdenesTrabajo);
IF @Faltan > 0 AND (SELECT COUNT(*) FROM Usuarios WHERE Rol = 2 AND Activo = 1) > 0
BEGIN
    CREATE TABLE #Orden (Seq int, Placa nvarchar(6) COLLATE DATABASE_DEFAULT, Estado int, MinutosAtras int, Observaciones nvarchar(300) COLLATE DATABASE_DEFAULT, ConMecanico bit, DiasEntrega int NULL);
    CREATE TABLE #Detalle (Seq int, Tipo char(1), Nombre nvarchar(60) COLLATE DATABASE_DEFAULT, Cantidad int);
    CREATE TABLE #Nuevas (Id int, Seq int);

    INSERT INTO #Orden (Seq, Placa, Estado, MinutosAtras, Observaciones, ConMecanico, DiasEntrega) VALUES
        (0, N'MPX421', 1, 3105, N'Mantenimiento preventivo programado.', 1, NULL),
        (1, N'JYM906', 1, 3094, N'Fuga de líquido debajo del motor.', 0, NULL),
        (2, N'HWF126', 2, 7280, N'La batería se descarga rápido.', 1, NULL),
        (3, N'MCY324', 2, 5971, N'Revisión previa a viaje largo.', 1, NULL),
        (4, N'PGR309', 2, 15976, N'Mantenimiento preventivo programado.', 1, NULL),
        (5, N'PXH802', 3, 17631, N'Pierde potencia al subir pendientes.', 1, NULL),
        (6, N'HBF805', 3, 3372, N'Pierde potencia al subir pendientes.', 1, NULL),
        (7, N'JXG993', 4, 22121, N'La batería se descarga rápido.', 1, 3),
        (8, N'VFD649', 4, 42023, N'La batería se descarga rápido.', 1, 5),
        (9, N'PVV188', 4, 104219, N'Vibración en el volante a alta velocidad.', 1, 5),
        (10, N'TYP111', 1, 5953, N'Vibración en el volante a alta velocidad.', 1, NULL),
        (11, N'MLK256', 1, 5907, N'Vibración en el volante a alta velocidad.', 0, NULL),
        (12, N'NVR523', 2, 1727, N'Cambio de aceite y revisión general.', 1, NULL),
        (13, N'PPS963', 2, 4510, N'Vibración en el volante a alta velocidad.', 1, NULL),
        (14, N'YGS451', 2, 15998, N'Pierde potencia al subir pendientes.', 1, NULL),
        (15, N'LGX435', 3, 18983, N'Pierde potencia al subir pendientes.', 1, NULL),
        (16, N'FLM976', 3, 24697, N'Pierde potencia al subir pendientes.', 1, NULL),
        (17, N'NSN178', 4, 112813, N'Mantenimiento preventivo programado.', 1, 2),
        (18, N'PNC620', 4, 128603, N'Testigo de motor encendido.', 1, 4),
        (19, N'LGN996', 4, 98453, N'Fuga de líquido debajo del motor.', 1, 3);

    INSERT INTO #Detalle (Seq, Tipo, Nombre, Cantidad) VALUES
        (2, 'S', N'Limpieza de cuerpo de aceleración', 1),
        (2, 'R', N'Bujía', 2),
        (3, 'S', N'Rectificado de discos', 1),
        (3, 'R', N'Radiador', 4),
        (4, 'S', N'Cambio de discos de freno', 1),
        (4, 'R', N'Pastillas de freno', 2),
        (4, 'R', N'Termostato', 2),
        (5, 'S', N'Cambio de faja de accesorios', 1),
        (5, 'S', N'Afinamiento de motor', 1),
        (5, 'R', N'Faja de accesorios', 3),
        (5, 'R', N'Zapatas de freno', 1),
        (6, 'S', N'Cambio de cables de bujía', 1),
        (6, 'S', N'Cambio de filtro de cabina', 1),
        (6, 'R', N'Líquido de frenos 1L', 2),
        (7, 'S', N'Cambio de faja de accesorios', 1),
        (7, 'S', N'Revisión de frenos', 1),
        (7, 'R', N'Bomba de agua', 3),
        (7, 'R', N'Faja de accesorios', 3),
        (7, 'R', N'Aceite de motor 5W-30 1L', 3),
        (8, 'S', N'Diagnóstico computarizado', 1),
        (8, 'S', N'Cambio de faja de accesorios', 1),
        (8, 'R', N'Filtro de aceite', 4),
        (9, 'S', N'Cambio de discos de freno', 1),
        (9, 'R', N'Faja de accesorios', 2),
        (9, 'R', N'Aceite de motor 10W-40 1L', 4),
        (12, 'S', N'Cambio de filtro de aire', 1),
        (12, 'R', N'Filtro de aire', 4),
        (13, 'S', N'Cambio de faja de accesorios', 1),
        (13, 'S', N'Afinamiento de motor', 1),
        (13, 'R', N'Filtro de aceite', 3),
        (13, 'R', N'Discos de freno', 3),
        (13, 'R', N'Termostato', 1),
        (14, 'S', N'Limpieza de inyectores', 1),
        (14, 'R', N'Faja de accesorios', 1),
        (15, 'S', N'Cambio de filtro de combustible', 1),
        (15, 'R', N'Filtro de cabina', 1),
        (15, 'R', N'Refrigerante 1 galón', 4),
        (15, 'R', N'Filtro de cabina', 2),
        (16, 'S', N'Limpieza de cuerpo de aceleración', 1),
        (16, 'R', N'Refrigerante 1 galón', 4),
        (16, 'R', N'Aceite de motor 10W-40 1L', 2),
        (17, 'S', N'Diagnóstico computarizado', 1),
        (17, 'R', N'Aceite de motor 10W-40 1L', 2),
        (18, 'S', N'Limpieza de cuerpo de aceleración', 1),
        (19, 'S', N'Afinamiento de motor', 1),
        (19, 'S', N'Cambio de filtro de aire', 1),
        (19, 'R', N'Filtro de aire', 2);

    -- Mecánicos activos numerados (el de cada orden se reparte en orden: 0, 1, 2, ...)
    ;WITH Mecanicos AS (
        SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) - 1 AS Pos FROM Usuarios WHERE Rol = 2 AND Activo = 1
    )
    INSERT INTO OrdenesTrabajo (FechaIngreso, FechaEntrega, Estado, CostoTotal, Observaciones, VehiculoId, MecanicoId, TokenChat)
    OUTPUT inserted.Id, 0 INTO #Nuevas (Id, Seq)
    SELECT TOP (@Faltan)
           DATEADD(MINUTE, -o.MinutosAtras, GETDATE()),
           CASE WHEN o.DiasEntrega IS NULL THEN NULL
                ELSE DATEADD(DAY, o.DiasEntrega, DATEADD(MINUTE, -o.MinutosAtras, GETDATE())) END,
           o.Estado, 0, o.Observaciones, v.Id,
           CASE WHEN o.ConMecanico = 1 THEN m.Id END,
           NEWID()
    FROM #Orden o
    JOIN Vehiculos v ON v.Placa = o.Placa
    LEFT JOIN Mecanicos m ON m.Pos = o.Seq % (SELECT COUNT(*) FROM Mecanicos)
    WHERE NOT EXISTS (SELECT 1 FROM OrdenesTrabajo x WHERE x.VehiculoId = v.Id)
    ORDER BY o.Seq;

    -- Relaciona cada orden nueva con su número de secuencia (por el vehículo)
    UPDATE n SET n.Seq = o.Seq
    FROM #Nuevas n
    JOIN OrdenesTrabajo ot ON ot.Id = n.Id
    JOIN Vehiculos v ON v.Id = ot.VehiculoId
    JOIN #Orden o ON o.Placa = v.Placa;

    -- Servicios: el subtotal sale del precio que tenga el servicio en la tabla
    INSERT INTO DetallesOrden (OrdenTrabajoId, ServicioId, RepuestoId, Cantidad, Subtotal)
    SELECT n.Id, s.Id, NULL, d.Cantidad, s.Precio * d.Cantidad
    FROM #Detalle d
    JOIN #Nuevas n ON n.Seq = d.Seq
    JOIN Servicios s ON s.Nombre = d.Nombre
    WHERE d.Tipo = 'S';

    -- Repuestos: igual, subtotal = precio x cantidad
    INSERT INTO DetallesOrden (OrdenTrabajoId, ServicioId, RepuestoId, Cantidad, Subtotal)
    SELECT n.Id, NULL, r.Id, d.Cantidad, r.Precio * d.Cantidad
    FROM #Detalle d
    JOIN #Nuevas n ON n.Seq = d.Seq
    JOIN Repuestos r ON r.Nombre = d.Nombre
    WHERE d.Tipo = 'R';

    -- Costo total de cada orden nueva = suma de sus detalles
    UPDATE ot SET CostoTotal = ISNULL((SELECT SUM(Subtotal) FROM DetallesOrden WHERE OrdenTrabajoId = ot.Id), 0)
    FROM OrdenesTrabajo ot
    JOIN #Nuevas n ON n.Id = ot.Id;

    -- Descuenta el stock de los repuestos usados (sin dejarlo en negativo)
    UPDATE r SET Stock = CASE WHEN r.Stock >= u.Usado THEN r.Stock - u.Usado ELSE 0 END
    FROM Repuestos r
    JOIN (SELECT d.RepuestoId, SUM(d.Cantidad) AS Usado
          FROM DetallesOrden d JOIN #Nuevas n ON n.Id = d.OrdenTrabajoId
          WHERE d.RepuestoId IS NOT NULL
          GROUP BY d.RepuestoId) u ON u.RepuestoId = r.Id;

    DROP TABLE #Nuevas;
    DROP TABLE #Detalle;
    DROP TABLE #Orden;
END;

-- ---------------------------------------------------------------- 7. Mensajes del chat de las órdenes (20)
-- Cuatro mensajes (cliente, taller, cliente, taller) en las primeras órdenes que no están pendientes.
SET @Faltan = @Minimo - (SELECT COUNT(*) FROM MensajesChat);
IF @Faltan > 0
BEGIN
    CREATE TABLE #MsgOrden (Placa nvarchar(6) COLLATE DATABASE_DEFAULT, Paso int, Emisor int, Texto nvarchar(1000) COLLATE DATABASE_DEFAULT);
    INSERT INTO #MsgOrden (Placa, Paso, Emisor, Texto) VALUES
        (N'HWF126', 0, 1, N'Hola, ¿ya revisaron mi vehículo?'),
        (N'HWF126', 1, 2, N'Hola, ya se hizo el diagnóstico y estamos avanzando.'),
        (N'HWF126', 2, 1, N'Entiendo, ¿hay algún problema adicional?'),
        (N'HWF126', 3, 2, N'Cualquier novedad se la informamos por aquí.'),
        (N'MCY324', 0, 1, N'Hola, estoy atento al avance de mi orden.'),
        (N'MCY324', 1, 2, N'Buen día, ya estamos trabajando en su vehículo.'),
        (N'MCY324', 2, 1, N'Gracias por avisar, quedo atento.'),
        (N'MCY324', 3, 2, N'Por ahora no hace falta nada más, gracias por su paciencia.'),
        (N'PGR309', 0, 1, N'Hola, ¿ya revisaron mi vehículo?'),
        (N'PGR309', 1, 2, N'Buen día, ya estamos trabajando en su vehículo.'),
        (N'PGR309', 2, 1, N'Entiendo, ¿hay algún problema adicional?'),
        (N'PGR309', 3, 2, N'Si surge algo adicional se lo consultamos antes.'),
        (N'PXH802', 0, 1, N'Hola, ¿ya revisaron mi vehículo?'),
        (N'PXH802', 1, 2, N'Buen día, todo va según lo previsto.'),
        (N'PXH802', 2, 1, N'Gracias por avisar, quedo atento.'),
        (N'PXH802', 3, 2, N'Cualquier novedad se la informamos por aquí.'),
        (N'HBF805', 0, 1, N'Hola, buenos días. ¿Cómo va mi vehículo?'),
        (N'HBF805', 1, 2, N'Buenas, estamos esperando un repuesto y seguimos con la reparación.'),
        (N'HBF805', 2, 1, N'Muchas gracias, ¿necesitan que apruebe algo más?'),
        (N'HBF805', 3, 2, N'Le avisamos apenas esté terminado.');

    INSERT INTO MensajesChat (OrdenTrabajoId, Emisor, NombreEmisor, Texto, TipoArchivo, ArchivoGuardado, ArchivoOriginal, Fecha)
    SELECT ot.Id, mo.Emisor,
           CASE WHEN mo.Emisor = 1 THEN ISNULL(c.Nombre, N'Cliente') ELSE ISNULL(mec.Nombre, N'Taller') END,
           mo.Texto, 0, NULL, NULL,
           CASE WHEN DATEADD(MINUTE, 20 + mo.Paso * 35, ot.FechaIngreso) > GETDATE()
                THEN DATEADD(MINUTE, -(4 - mo.Paso), GETDATE())
                ELSE DATEADD(MINUTE, 20 + mo.Paso * 35, ot.FechaIngreso) END
    FROM #MsgOrden mo
    JOIN Vehiculos v ON v.Placa = mo.Placa
    JOIN OrdenesTrabajo ot ON ot.VehiculoId = v.Id
    JOIN Clientes c ON c.Id = v.ClienteId
    LEFT JOIN Usuarios mec ON mec.Id = ot.MecanicoId
    WHERE ot.Estado <> 1
      AND NOT EXISTS (SELECT 1 FROM MensajesChat x WHERE x.OrdenTrabajoId = ot.Id)
    ORDER BY ot.Id, mo.Paso;

    DROP TABLE #MsgOrden;
END;

-- ---------------------------------------------------------------- 8. Mensajes directos administrador - cliente (22)
-- Una conversación por cliente. Las de 5 mensajes terminan con un mensaje del cliente sin leer.
-- Se deja limpio el cliente de prueba del WhatsApp (DNI de relleno 00000000).
SET @Faltan = @Minimo - (SELECT COUNT(*) FROM MensajesDirectos);
IF @Faltan > 0
BEGIN
    CREATE TABLE #MsgDirecto (Conversacion int, Paso int, Emisor int, Texto nvarchar(1000) COLLATE DATABASE_DEFAULT, MinutosAtras int, Leido bit);
    INSERT INTO #MsgDirecto (Conversacion, Paso, Emisor, Texto, MinutosAtras, Leido) VALUES
        (0, 0, 1, N'Hola, quisiera agendar una revisión para mi vehículo.', 2860, 1),
        (0, 1, 2, N'Sí, tenemos espacio de lunes a sábado.', 2837, 1),
        (0, 2, 1, N'¿Cuánto cuesta el cambio de aceite?', 2755, 1),
        (0, 3, 2, N'Atendemos hasta las 5 de la tarde.', 2683, 1),
        (0, 4, 1, N'Perfecto, voy el viernes por la mañana.', 2596, 1),
        (0, 5, 2, N'A usted, que tenga un buen día.', 2568, 1),
        (1, 0, 1, N'Hola, quisiera agendar una revisión para mi vehículo.', 9992, 1),
        (1, 1, 2, N'Sí, tenemos espacio de lunes a sábado.', 9919, 1),
        (1, 2, 1, N'¿Cuánto cuesta el cambio de aceite?', 9843, 1),
        (1, 3, 2, N'Atendemos hasta las 5 de la tarde.', 9759, 1),
        (1, 4, 1, N'Perfecto, voy el viernes por la mañana.', 9742, 0),
        (2, 0, 1, N'Hola, quisiera agendar una revisión para mi vehículo.', 4265, 1),
        (2, 1, 2, N'Sí, tenemos espacio de lunes a sábado.', 4233, 1),
        (2, 2, 1, N'¿Cuánto cuesta el cambio de aceite?', 4215, 1),
        (2, 3, 2, N'Atendemos hasta las 5 de la tarde.', 4187, 1),
        (2, 4, 1, N'Perfecto, voy el viernes por la mañana.', 4122, 1),
        (2, 5, 2, N'A usted, que tenga un buen día.', 4096, 1),
        (3, 0, 1, N'Hola, quisiera agendar una revisión para mi vehículo.', 4237, 1),
        (3, 1, 2, N'Sí, tenemos espacio de lunes a sábado.', 4190, 1),
        (3, 2, 1, N'¿Cuánto cuesta el cambio de aceite?', 4173, 1),
        (3, 3, 2, N'Atendemos hasta las 5 de la tarde.', 4153, 1),
        (3, 4, 1, N'Perfecto, voy el viernes por la mañana.', 4129, 0);

    ;WITH Elegidos AS (
        SELECT Id, Nombre, ROW_NUMBER() OVER (ORDER BY Id) - 1 AS Pos
        FROM Clientes c
        WHERE c.Dni <> '00000000'
          AND NOT EXISTS (SELECT 1 FROM MensajesDirectos m WHERE m.ClienteId = c.Id)
    )
    INSERT INTO MensajesDirectos (ClienteId, Emisor, NombreEmisor, Texto, Fecha, Leido)
    SELECT e.Id, d.Emisor,
           CASE WHEN d.Emisor = 1 THEN e.Nombre ELSE N'Administrador' END,
           d.Texto, DATEADD(MINUTE, -d.MinutosAtras, GETDATE()), d.Leido
    FROM #MsgDirecto d
    JOIN Elegidos e ON e.Pos = d.Conversacion
    ORDER BY e.Id, d.Paso;

    DROP TABLE #MsgDirecto;
END;

COMMIT TRANSACTION;

-- ---------------------------------------------------------------- Resumen
SELECT 'Administradores' AS Tabla, COUNT(*) AS Total FROM Usuarios WHERE Rol = 1
UNION ALL SELECT 'Mecánicos', COUNT(*) FROM Usuarios WHERE Rol = 2
UNION ALL SELECT 'Clientes', COUNT(*) FROM Clientes
UNION ALL SELECT 'Vehículos', COUNT(*) FROM Vehiculos
UNION ALL SELECT 'Servicios', COUNT(*) FROM Servicios
UNION ALL SELECT 'Repuestos', COUNT(*) FROM Repuestos
UNION ALL SELECT 'Órdenes de trabajo', COUNT(*) FROM OrdenesTrabajo
UNION ALL SELECT 'Detalles de orden', COUNT(*) FROM DetallesOrden
UNION ALL SELECT 'Mensajes de órdenes', COUNT(*) FROM MensajesChat
UNION ALL SELECT 'Mensajes directos', COUNT(*) FROM MensajesDirectos;

