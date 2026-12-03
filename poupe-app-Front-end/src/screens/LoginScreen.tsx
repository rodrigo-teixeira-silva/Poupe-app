import React, { useState } from 'react';
import { ActivityIndicator, KeyboardAvoidingView, Platform, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useStore } from '../store';
import { C, R } from '../theme';
import { Field, inputStyle } from '../components/Sheet';
import { mensagemDeErro } from '../api/client';

type Modo = 'entrar' | 'cadastrar';

// Entrar ou criar conta. Cada usuário tem os próprios dados (categorias, meses, lançamentos...).
// A senha precisa ter 8 caracteres ou mais, com número, letra maiúscula e minúscula (regra da API).
export default function LoginScreen() {
  const { entrar, cadastrar } = useStore();
  const [modo, setModo] = useState<Modo>('entrar');
  const [email, setEmail] = useState('');
  const [senha, setSenha] = useState('');
  const [erro, setErro] = useState<string | null>(null);
  const [enviando, setEnviando] = useState(false);

  const enviar = async () => {
    if (!email.trim() || !senha) {
      setErro('Informe o e-mail e a senha.');
      return;
    }
    setErro(null);
    setEnviando(true);
    try {
      await (modo === 'entrar' ? entrar(email, senha) : cadastrar(email, senha));
    } catch (e) {
      setErro(mensagemDeErro(e));
      setEnviando(false);
    }
  };

  const trocarModo = () => {
    setModo(modo === 'entrar' ? 'cadastrar' : 'entrar');
    setErro(null);
  };

  return (
    <KeyboardAvoidingView style={{ flex: 1, backgroundColor: C.ink }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
      <ScrollView contentContainerStyle={s.container} keyboardShouldPersistTaps="handled">
        <View style={s.marca}>
          <Ionicons name="wallet-outline" size={44} color={C.onInk} />
          <Text style={s.titulo}>Poup</Text>
          <Text style={s.subtitulo}>Controle financeiro pessoal</Text>
        </View>

        <View style={s.card}>
          <Text style={s.h2}>{modo === 'entrar' ? 'Entrar' : 'Criar conta'}</Text>

          <Field label="E-mail">
            <TextInput
              style={inputStyle}
              value={email}
              onChangeText={setEmail}
              autoCapitalize="none"
              autoCorrect={false}
              keyboardType="email-address"
              textContentType="emailAddress"
              placeholder="voce@exemplo.com"
              placeholderTextColor={C.muted}
            />
          </Field>
          <Field label="Senha">
            <TextInput
              style={inputStyle}
              value={senha}
              onChangeText={setSenha}
              secureTextEntry
              textContentType={modo === 'entrar' ? 'password' : 'newPassword'}
              placeholder={modo === 'cadastrar' ? 'Mín. 8, com número, maiúscula e minúscula' : ''}
              placeholderTextColor={C.muted}
              onSubmitEditing={enviar}
            />
          </Field>

          {erro && <Text style={s.erro}>{erro}</Text>}

          <Pressable style={[s.botao, enviando && { opacity: 0.7 }]} onPress={enviar} disabled={enviando}>
            {enviando ? (
              <ActivityIndicator color={C.onInk} />
            ) : (
              <Text style={s.botaoTexto}>{modo === 'entrar' ? 'Entrar' : 'Criar conta'}</Text>
            )}
          </Pressable>

          <Pressable onPress={trocarModo} hitSlop={8} style={{ marginTop: 16, alignSelf: 'center' }}>
            <Text style={s.link}>{modo === 'entrar' ? 'Não tem conta? Criar conta' : 'Já tem conta? Entrar'}</Text>
          </Pressable>
        </View>
      </ScrollView>
    </KeyboardAvoidingView>
  );
}

const s = StyleSheet.create({
  container: { flexGrow: 1, justifyContent: 'center', padding: 20 },
  marca: { alignItems: 'center', marginBottom: 28 },
  titulo: { color: C.onInk, fontSize: 32, fontWeight: '800', marginTop: 8 },
  subtitulo: { color: C.onInkMuted, fontSize: 14, marginTop: 4 },
  card: { backgroundColor: C.surface, borderRadius: R.lg, padding: 20 },
  h2: { color: C.ink, fontSize: 20, fontWeight: '700', marginBottom: 12 },
  erro: { color: C.neg, backgroundColor: C.negBg, borderRadius: R.sm, padding: 10, fontSize: 13, marginBottom: 12, lineHeight: 18 },
  botao: { backgroundColor: C.ink, borderRadius: R.md, paddingVertical: 14, alignItems: 'center', marginTop: 4 },
  botaoTexto: { color: C.onInk, fontWeight: '700', fontSize: 16 },
  link: { color: C.inkSoft, fontWeight: '600', fontSize: 14 },
});
