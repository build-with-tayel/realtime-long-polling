import { StatusBar } from 'expo-status-bar';
import { StyleSheet, Text, View } from 'react-native';
import { config } from './src/config';

export default function App() {
  return (
    <View style={styles.container}>
      <Text style={styles.title}>Realtime Long Polling</Text>
      <Text style={styles.apiUrl}>API: {config.apiBaseUrl}</Text>
      <StatusBar style="auto" />
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: '#fff',
    alignItems: 'center',
    justifyContent: 'center',
  },
  title: {
    color: '#111827',
    fontSize: 28,
    fontWeight: '700',
  },
  apiUrl: {
    color: '#475569',
    fontSize: 16,
    marginTop: 12,
  },
});
