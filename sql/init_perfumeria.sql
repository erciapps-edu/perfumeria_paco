-- Reinicio de tablas
DROP TABLE IF EXISTS imagenes_perfume CASCADE;
DROP TABLE IF EXISTS perfumes CASCADE;
DROP TABLE IF EXISTS proveedores CASCADE;
DROP TABLE IF EXISTS categorias CASCADE;

-- 1. Tabla: Categorías
CREATE TABLE categorias (
    id SERIAL PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL UNIQUE,
    familia_olfativa VARCHAR(100),
    descripcion TEXT
);

-- 2. Tabla: Proveedores
CREATE TABLE proveedores (
    id SERIAL PRIMARY KEY,
    nombre VARCHAR(150) NOT NULL UNIQUE,
    pais VARCHAR(100),
    telefono VARCHAR(50),
    email VARCHAR(150)
);

-- 3. Tabla: Perfumes
CREATE TABLE perfumes (
    id SERIAL PRIMARY KEY,
    nombre VARCHAR(150) NOT NULL,
    referencia_sku VARCHAR(50) NOT NULL UNIQUE,
    categoria_id INT NOT NULL REFERENCES categorias(id) ON DELETE RESTRICT,
    proveedor_id INT NOT NULL REFERENCES proveedores(id) ON DELETE RESTRICT,
    precio NUMERIC(10, 2) NOT NULL DEFAULT 0.00,
    stock INT NOT NULL DEFAULT 0,
    volumen_ml INT NOT NULL DEFAULT 100,
    genero VARCHAR(30) NOT NULL DEFAULT 'Unisex',
    fecha_lanzamiento TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    es_edicion_limitada BOOLEAN NOT NULL DEFAULT FALSE,
    notas_edicion_limitada TEXT,
    tiene_descuento BOOLEAN NOT NULL DEFAULT FALSE,
    porcentaje_descuento NUMERIC(5, 2) NOT NULL DEFAULT 0.00,
    descripcion TEXT,
    activo BOOLEAN NOT NULL DEFAULT TRUE
);

-- 4. Tabla: Imágenes de Perfumes
CREATE TABLE imagenes_perfume (
    id SERIAL PRIMARY KEY,
    perfume_id INT NOT NULL REFERENCES perfumes(id) ON DELETE CASCADE,
    nombre_archivo VARCHAR(255) NOT NULL,
    ruta_dropbox VARCHAR(500) DEFAULT '',
    es_principal BOOLEAN NOT NULL DEFAULT FALSE,
    orden INT NOT NULL DEFAULT 0
);

CREATE INDEX idx_perfumes_categoria ON perfumes(categoria_id);
CREATE INDEX idx_perfumes_proveedor ON perfumes(proveedor_id);
CREATE INDEX idx_imagenes_perfume ON imagenes_perfume(perfume_id);

-- Datos de prueba
INSERT INTO categorias (nombre, familia_olfativa, descripcion) VALUES
('Cítrico Marino', 'Cítrica / Acuática', 'Fragancias frescas con notas oceánicas y de bergamota.'),
('Oriental Especiado', 'Oriental', 'Notas cálidas de ámbar, canela, vainilla y maderas.'),
('Floral Gourmand', 'Floral', 'Acordes de flores blancas con café negro y vainilla.'),
('Amaderado Aromático', 'Amaderada', 'Notas de cedro, sándalo y pimienta rosa.');

INSERT INTO proveedores (nombre, pais, telefono, email) VALUES
('L''Oréal Luxe España', 'España', '+34 912 345 678', 'contacto@es.loreal.com'),
('Puig Group', 'España', '+34 934 000 000', 'pedidos@puig.com'),
('LVMH Fragrance Brands', 'Francia', '+33 1 44 13 22 22', 'b2b@lvmh.fr'),
('Coty Prestige', 'Estados Unidos', '+1 212 389 7000', 'orders@coty.com');

INSERT INTO perfumes (
    nombre, referencia_sku, categoria_id, proveedor_id, precio, stock,
    volumen_ml, genero, fecha_lanzamiento, es_edicion_limitada, notas_edicion_limitada,
    tiene_descuento, porcentaje_descuento, descripcion, activo
) VALUES
('Acqua Di Giò Profondo', 'ADG-PROF-100', 1, 1, 95.50, 15, 100, 'Hombre', '2023-03-15T00:00:00Z', FALSE, NULL, TRUE, 15.00, 'Frescura marina intensa con mandarina verde.', TRUE),
('Sauvage Elixir', 'SAUV-ELX-60', 4, 3, 145.00, 3, 60, 'Hombre', '2022-09-01T00:00:00Z', FALSE, NULL, FALSE, 0.00, 'Notas especiadas y maderas ricas.', TRUE),
('Black Opium Le Parfum', 'BOP-LP-90', 3, 1, 110.00, 8, 90, 'Mujer', '2023-01-10T00:00:00Z', FALSE, NULL, TRUE, 10.00, 'Café negro y cuarteto de vainillas.', TRUE),
('One Million Golden Oud', '1M-GOLD-100', 2, 2, 130.00, 4, 100, 'Hombre', '2024-05-01T00:00:00Z', TRUE, 'Numerada con tapón de oro.', FALSE, 0.00, 'Oud y cuero.', TRUE),
('CK Everyone Eau de Parfum', 'CK-EVERY-100', 1, 4, 58.00, 25, 100, 'Unisex', '2022-04-12T00:00:00Z', FALSE, NULL, FALSE, 0.00, 'Cítrico vegano con té negro.', TRUE);

INSERT INTO imagenes_perfume (perfume_id, nombre_archivo, ruta_dropbox, es_principal, orden) VALUES
(1, 'adg_profondo.jpg', '/perfumeria/1/adg_profondo.jpg', TRUE, 0),
(2, 'sauvage_elixir.jpg', '/perfumeria/2/sauvage_elixir.jpg', TRUE, 0),
(3, 'black_opium.jpg', '/perfumeria/3/black_opium.jpg', TRUE, 0);
