export async function register() {
  if (process.env.NEXT_RUNTIME === "nodejs"
      && (process.env.OTEL_EXPORTER_OTLP_ENDPOINT || process.env.OTEL_EXPORTER_OTLP_TRACES_ENDPOINT)) {
    const { registerTracing } = await import("./tracing");
    registerTracing();
  }
}
