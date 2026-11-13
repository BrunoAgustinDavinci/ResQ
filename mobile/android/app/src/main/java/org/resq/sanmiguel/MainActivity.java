package org.resq.sanmiguel;

import android.os.Bundle;
import android.webkit.CookieManager;
import com.getcapacitor.BridgeActivity;

public class MainActivity extends BridgeActivity {
    @Override
    public void onCreate(Bundle savedInstanceState) {
        // Cerrar la app cierra la sesion: al abrirla de nuevo se pide el ingreso.
        CookieManager.getInstance().removeAllCookies(null);
        super.onCreate(savedInstanceState);
    }
}
