# Modelos faciales

La compilación con `/p:PrepararBiometriaFacial=true` prepara los modelos que faltan para el piloto. Para descargarlos o repararlos manualmente, ejecuta desde la raíz del repositorio:

```powershell
powershell -ExecutionPolicy Bypass -File .\Scripts\Preparar-ModelosFaciales.ps1
```

La preparación descarga aproximadamente 39 MB desde revisiones fijas y comprueba cada archivo por hash. Cuando ambos modelos están en esta carpeta, la compilación los copia a `Modelos` junto al ejecutable. La captura facial usa esa copia.

| Archivo | Hash | Fuente |
| --- | --- | --- |
| face_detection_yunet_2023mar.onnx | SHA256 `8f2383e4dd3cfbb4553ea8718107fc0423210dc964f9f4280604804ed2552fa4` | [OpenCV Zoo](https://github.com/opencv/opencv_zoo/tree/48b10fa505aeb51fbd127fc60a5c660040e823b7/models/face_detection_yunet), licencia MIT en LICENSE-YuNet.txt |
| face_recognition_sface_2021dec.onnx | SHA256 `0ba9fbfa01b5270c96627c4ef784da859931e02f04419c829e83484087c34e79` | [OpenCV Zoo](https://github.com/opencv/opencv_zoo/tree/48b10fa505aeb51fbd127fc60a5c660040e823b7/models/face_recognition_sface), licencia Apache 2.0 en LICENSE-SFace.txt |

OpenCvSharp captura la imagen, detecta el rostro con YuNet y lo alinea a 112 × 112 usando cinco puntos. ONNX Runtime ejecuta SFace y devuelve un vector normalizado de 128 valores, con el mismo preprocesamiento que las plantillas existentes. [Implementación SFace de OpenCV](https://github.com/opencv/opencv/blob/4.10.0/modules/objdetect/src/face_recognize.cpp)
