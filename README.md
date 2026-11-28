# Rutas de entrega (Taller - Archivos planos y grafos)

Programa de consola en C# (.NET 10) que lee el mapa de una ciudad y la lista de paquetes del día desde
archivos planos, y planea la ruta más corta que encuentra para que un domiciliario recoja y entregue
todos los paquetes, respetando el sentido de las calles.

## Estructura

| Carpeta / archivo | Contenido |
|---|---|
| `Backend/` | Grafo dirigido (`Graph`, `Edge`), lectura y validación de archivos (`FlatFileReader`, `CityFile`, `PackageFile`), Dijkstra (`ShortestPaths`, `DistanceTable`), planificador (`RoutePlanner`) y salida (`RoutePrinter`). |
| `Frontend/` | `Program.cs`: recibe los argumentos, llama al backend y muestra la ruta. |
| `city.txt`, `packages.txt` | Datos del taller (100 ubicaciones, 142 calles, 30 paquetes). |
| `city_mini.txt`, `packages_mini.txt` | Ejemplo pequeño de la sección 6 (inicio en `A`). |

## Cómo ejecutarlo

Requisito: SDK de .NET 10.

Dentro de la carpeta `Frontend`:

```
cd Frontend
dotnet run -- city.txt packages.txt D
```

O desde la raíz del repositorio:

```
dotnet run --project Frontend -- city.txt packages.txt D
```

- Los argumentos son: archivo del mapa, archivo de paquetes y ubicación inicial.
- Si se ejecuta sin argumentos (`dotnet run`), el programa los pide por consola; dejar la respuesta en blanco toma `city.txt`, `packages.txt` y `D`.
- Si un archivo no está en la carpeta actual, se busca junto al programa (la compilación copia allí los `.txt` de la raíz).
- Si hay errores en los archivos (formato, distancias no válidas, ubicaciones que no existen, paquetes sin recogida o sin entrega, calles repetidas, etc.) se muestran todos juntos con su número de línea y el programa termina con código 1. Lo mismo pasa si alguna ubicación no se puede alcanzar respetando el sentido de las calles.

Ejemplo pequeño:

```
dotnet run -- city_mini.txt packages_mini.txt A
```

## Estrategia

### 1. Distancias más cortas con Dijkstra

El mapa es un grafo **dirigido y con pesos**: una calle `TwoWay` son dos aristas (una en cada sentido) y una
`OneWay` es una sola. Como las calles tienen longitudes distintas, el camino con menos calles no siempre es
el más corto, por eso se usa **Dijkstra con una cola de prioridad** y no un recorrido en anchura.

Solo importan los puntos donde hay algo que hacer: la ubicación inicial y las ubicaciones de recogida y
entrega (41 puntos). Se ejecuta Dijkstra una vez desde cada uno de ellos y se guarda una tabla de distancias
y caminos. Así, el planificador solo consulta la tabla y nunca vuelve a recorrer el grafo. Como el grafo es
dirigido, la tabla no es simétrica: por ejemplo, de `AQ` a `BS` hay 250 m, pero de `BS` a `AQ` hay 1630 m.

Antes de planear, se verifica que desde el inicio y desde cada punto se puedan alcanzar todos los demás; si
no, no existe ninguna ruta válida y el programa lo informa.

### 2. Construir una ruta y luego mejorarla

Una ruta es una lista de tareas (recoger o entregar un paquete en una ubicación). Es válida si cada paquete
se recoge una vez en su lugar de recogida y se entrega una vez en su lugar de entrega, **después** de
recogerlo. El domiciliario no tiene que volver al inicio.

1. **Vecino más cercano (voraz):** desde donde está, ir siempre a la tarea válida más cercana. Es rápida,
   pero se "encierra": al final quedan tareas lejanas y regados de ida y vuelta. Da **40.52 km**.
2. **Inserción:** se empieza con una ruta vacía y se meten los paquetes uno por uno. Para cada paquete se
   prueban todas las parejas de posiciones (recogida antes que la entrega) y se escoge la que agrega menos
   metros. El resultado depende del orden en que se metan los paquetes.
3. **Reubicación:** se saca cada paquete de la ruta (su recogida y su entrega) y se vuelve a meter en sus
   mejores posiciones. Se repite mientras alguna pasada acorte la ruta. Esto corrige decisiones que fueron
   buenas al principio pero malas cuando ya estaban todos los paquetes.
4. **Reinicios:** como la inserción depende del orden, se repite el proceso con la ruta voraz, con el orden
   por id y con 200 órdenes aleatorios, mejorando cada una con reubicación, y se queda la más corta. El
   generador aleatorio usa una **semilla fija**, así que el programa siempre da la misma ruta.

Con esto la ruta baja de 40.52 km a **30.38 km**, y en el ejemplo pequeño se obtiene el óptimo de **2.44 km**
(la voraz da 2.64 km). Todo tarda menos de un segundo.

Al final se verifica la ruta con `IsValid` y la salida comprueba que la suma de los tramos impresos sea igual
al total calculado.

### ¿Por qué no se prueban todas las combinaciones?

Con 30 paquetes hay 60 tareas. Los órdenes posibles de 60 tareas son 60!, y aunque solo la mitad de cada
pareja es válida (recoger antes de entregar), quedan 60! / 2³⁰ ≈ 7.7 × 10⁷², un número con 73 cifras.
Aunque un computador revisara mil millones de rutas por segundo, tardaría muchísimo más que la edad del
universo. Por eso se usa una heurística: no garantiza la ruta óptima, pero encuentra una muy buena en
menos de un segundo.

## Salida con `city.txt`, `packages.txt` y `D`

```
Start location: D
Packages: 30   Locations: 100   Streets: 142 (30 one-way)

 1. At D: pick up package 18.
 2. Go from D to AR (1110 m): pick up package 20.
      Path: D -> BT -> P -> CB -> AD -> AR
 3. Go from AR to BB (150 m): pick up package 16.
      Path: AR -> BB
 4. Go from BB to AJ (400 m): pick up packages 23 and 26.
      Path: BB -> AJ
 5. Go from AJ to BE (1660 m): pick up package 7.
      Path: AJ -> BB -> AR -> AD -> CB -> P -> BT -> BE
 6. Go from BE to X (490 m): pick up package 12.
      Path: BE -> E -> X
 7. Go from X to BU (560 m): pick up packages 8 and 28.
      Path: X -> B -> BU
 8. Go from BU to CN (430 m): pick up packages 1, 2 and 3.
      Path: BU -> CN
 9. Go from CN to AM (780 m): pick up package 30.
      Path: CN -> BU -> AM
10. Go from AM to AX (270 m): pick up package 17.
      Path: AM -> AK -> AX
11. Go from AX to AQ (170 m): pick up package 9.
      Path: AX -> AQ
12. Go from AQ to BS (250 m): pick up package 25.
      Path: AQ -> BS
13. Go from BS to CS (310 m): pick up package 19.
      Path: BS -> CS
14. Go from CS to CR (830 m): deliver package 20.
      Path: CS -> BS -> CT -> CR
15. Go from CR to CH (680 m): pick up package 10.
      Path: CR -> BO -> CJ -> CH
16. Go from CH to CV (510 m): deliver package 28.
      Path: CH -> CJ -> CV
17. Go from CV to CU (540 m): pick up package 15.
      Path: CV -> BX -> CU
18. Go from CU to M (1060 m): deliver package 1.
      Path: CU -> CV -> W -> CM -> M
19. Go from M to AE (430 m): deliver package 26.
      Path: M -> CM -> AE
20. Go from AE to AP (370 m): pick up package 5.
      Path: AE -> AP
21. Go from AP to BV (1290 m): deliver package 19.
      Path: AP -> AM -> AK -> AX -> F -> BV
22. Go from BV to AB (470 m): pick up package 4.
      Path: BV -> AB
23. Go from AB to BW (2360 m): deliver package 30.
      Path: AB -> BV -> F -> AX -> S -> K -> N -> BW
24. Go from BW to CL (270 m): pick up package 14.
      Path: BW -> CL
25. Go from CL to R (360 m): pick up packages 6 and 21.
      Path: CL -> R
26. Go from R to BN (810 m): deliver package 7.
      Path: R -> CL -> BN
27. Go from BN to AI (1130 m): pick up package 24.
      Path: BN -> Y -> AV -> CG -> AI
28. Go from AI to AO (170 m): deliver package 3 and pick up package 11.
      Path: AI -> AO
29. Go from AO to BM (720 m): deliver packages 2 and 10.
      Path: AO -> AI -> AS -> BM
30. Go from BM to BI (1750 m): pick up package 13.
      Path: BM -> AS -> BH -> BL -> CO -> BI
31. Go from BI to BY (990 m): deliver package 16.
      Path: BI -> CO -> AZ -> V -> O -> BY
32. Go from BY to Q (390 m): pick up packages 22 and 29.
      Path: BY -> Q
33. Go from Q to AA (1450 m): deliver package 12.
      Path: Q -> BJ -> CI -> Z -> AA
34. Go from AA to AC (900 m): deliver package 17.
      Path: AA -> Z -> CI -> AC
35. Go from AC to CD (130 m): deliver package 25.
      Path: AC -> CD
36. Go from CD to BF (710 m): deliver packages 18 and 23.
      Path: CD -> BA -> AG -> BF
37. Go from BF to AP (760 m): deliver packages 11 and 22.
      Path: BF -> X -> B -> AP
38. Go from AP to AT (350 m): deliver packages 14 and 15 and pick up package 27.
      Path: AP -> AT
39. Go from AT to AQ (200 m): deliver package 6.
      Path: AT -> AQ
40. Go from AQ to CT (350 m): deliver package 4.
      Path: AQ -> BS -> CT
41. Go from CT to T (1420 m): deliver packages 24 and 27.
      Path: CT -> BK -> CV -> W -> CF -> T
42. Go from T to BE (440 m): deliver package 21.
      Path: T -> BE
43. Go from BE to CP (460 m): deliver package 9.
      Path: BE -> BT -> CP
44. Go from CP to AD (670 m): deliver packages 5 and 13.
      Path: CP -> BT -> P -> CB -> AD
45. Go from AD to AR (280 m): deliver package 8.
      Path: AD -> AR
46. Go from AR to AJ (550 m): deliver package 29.
      Path: AR -> BB -> AJ

All packages were picked up and delivered.
Total distance: 30.38 km
```

## Salida del ejemplo pequeño (`city_mini.txt`, `packages_mini.txt`, `A`)

```
Start location: A
Packages: 3   Locations: 7   Streets: 7 (1 one-way)

 1. Go from A to E (550 m): pick up package 2.
      Path: A -> B -> E
 2. Go from E to C (350 m): pick up package 1.
      Path: E -> B -> C
 3. Go from C to D (200 m): deliver package 2.
      Path: C -> D
 4. Go from D to G (520 m): deliver package 1 and pick up package 3.
      Path: D -> F -> G
 5. Go from G to A (820 m): deliver package 3.
      Path: G -> F -> E -> B -> A

All packages were picked up and delivered.
Total distance: 2.44 km
```
