import React, { useState } from "react";
import {
  View,
  Text,
  Pressable,
  ActivityIndicator,
  StyleSheet,
} from "react-native";
import { SafeAreaProvider, SafeAreaView } from "react-native-safe-area-context";
import { StatusBar } from "expo-status-bar";
import { Ionicons } from "@expo/vector-icons";
import { StoreProvider, useStore } from "./src/store";
import { C } from "./src/theme";
import HomeScreen from "./src/screens/HomeScreen";
import ResumoScreen from "./src/screens/ResumoScreen";
import MesScreen from "./src/screens/MesScreen";
import ParcelasScreen from "./src/screens/ParcelasScreen";
import ConfigScreen from "./src/screens/ConfigScreen";
import LoginScreen from "./src/screens/LoginScreen";
import type { TabKey } from "./src/types";
import { API_URL } from "./src/services/config";

type IconName = React.ComponentProps<typeof Ionicons>["name"];
const TABS: { key: TabKey; label: string; on: IconName; off: IconName }[] = [
  { key: "inicio", label: "Início", on: "home", off: "home-outline" },
  {
    key: "resumo",
    label: "Resumo",
    on: "stats-chart",
    off: "stats-chart-outline",
  },
  { key: "mes", label: "Mês", on: "calendar", off: "calendar-outline" },
  { key: "parcelas", label: "Parcelas", on: "layers", off: "layers-outline" },
  { key: "config", label: "Ajustes", on: "settings", off: "settings-outline" },
];

function Shell() {
  const { sessao, iniciando, ready, erro, recarregar } = useStore();
  const [tab, setTab] = useState<TabKey>("inicio");
  const [month, setMonth] = useState<number>(new Date().getMonth() + 1);

  // Sem login: tela de entrar/criar conta (enquanto lê a sessão salva, mostra o indicador)
  if (!iniciando && !sessao) {
    return (
      <SafeAreaView style={{ flex: 1, backgroundColor: C.ink }} edges={["top", "bottom"]}>
        <StatusBar style="light" />
        <LoginScreen />
      </SafeAreaView>
    );
  }

  if (!ready) {
    return (
      <View
        style={{
          flex: 1,
          alignItems: "center",
          justifyContent: "center",
          backgroundColor: C.bg,
          padding: 24,
        }}
      >
        {erro ? (
          // Não conseguiu carregar da API: mostra o motivo e permite tentar de novo
          <>
            <Ionicons name="cloud-offline-outline" size={40} color={C.muted} />
            <Text style={s.erroTitulo}>Sem conexão com a API</Text>
            <Text style={s.erroTexto}>{erro}</Text>
            <Text style={s.erroTexto}>Endereço configurado: {API_URL}</Text>
            <Pressable style={s.erroBotao} onPress={recarregar}>
              <Text style={{ color: C.onInk, fontWeight: "700" }}>Tentar novamente</Text>
            </Pressable>
          </>
        ) : (
          <ActivityIndicator color={C.ink} />
        )}
      </View>
    );
  }

  return (
    <SafeAreaView
      style={{ flex: 1, backgroundColor: tab === "inicio" ? C.ink : C.bg }}
      edges={["top", "bottom"]}
    >
      <StatusBar style={tab === "inicio" ? "light" : "dark"} />
      {erro && (
        // A conexão caiu depois de carregar: os dados na tela podem estar desatualizados
        <Pressable style={s.aviso} onPress={recarregar}>
          <Text style={s.avisoTexto}>Sem conexão com a API. Toque para tentar de novo.</Text>
        </Pressable>
      )}
      <View style={{ flex: 1, backgroundColor: C.bg }}>
        {tab === "inicio" && <HomeScreen month={month} onNavigate={setTab} />}
        {tab === "resumo" && (
          <ResumoScreen
            onOpenMonth={(m) => {
              setMonth(m);
              setTab("mes");
            }}
          />
        )}
        {tab === "mes" && <MesScreen month={month} setMonth={setMonth} />}
        {tab === "parcelas" && <ParcelasScreen />}
        {tab === "config" && <ConfigScreen />}
      </View>

      <View style={s.bar}>
        {TABS.map((t) => {
          const on = tab === t.key;
          return (
            <Pressable key={t.key} style={s.tab} onPress={() => setTab(t.key)}>
              <Ionicons
                name={on ? t.on : t.off}
                size={22}
                color={on ? C.ink : C.muted}
              />
              <Text
                style={[s.tabText, on && { color: C.ink, fontWeight: "800" }]}
              >
                {t.label}
              </Text>
            </Pressable>
          );
        })}
      </View>
    </SafeAreaView>
  );
}

export default function App() {
  return (
    <SafeAreaProvider>
      <StoreProvider>
        <Shell />
      </StoreProvider>
    </SafeAreaProvider>
  );
}

const s = StyleSheet.create({
  erroTitulo: { color: C.ink, fontSize: 18, fontWeight: "700", marginTop: 12 },
  erroTexto: { color: C.muted, fontSize: 13, textAlign: "center", marginTop: 8, lineHeight: 19 },
  erroBotao: { backgroundColor: C.ink, borderRadius: 12, paddingVertical: 12, paddingHorizontal: 20, marginTop: 20 },
  aviso: { backgroundColor: C.warnBg, paddingVertical: 8, paddingHorizontal: 16 },
  avisoTexto: { color: C.warn, fontSize: 13, fontWeight: "600", textAlign: "center" },
  bar: {
    flexDirection: "row",
    backgroundColor: C.surface,
    borderTopWidth: StyleSheet.hairlineWidth,
    borderTopColor: C.line,
    paddingTop: 8,
    paddingBottom: 6,
  },
  tab: { flex: 1, alignItems: "center", gap: 2 },
  tabText: { fontSize: 11, fontWeight: "600", color: C.muted },
});
