import { OTLPTraceExporter } from "@opentelemetry/exporter-trace-otlp-http";
import { NodeSDK } from "@opentelemetry/sdk-node";
import { BatchSpanProcessor, type ReadableSpan } from "@opentelemetry/sdk-trace";

const urlAttributes = ["http.target", "http.url", "url.full", "url.path", "url.query"];

function containsSensitiveValue(query: string) {
  return Array.from(new URLSearchParams(query).keys()).some((key) => ["token", "email", "x-amz-signature", "x-amz-credential"].includes(key.toLowerCase()));
}

class SensitiveQueryProcessor extends BatchSpanProcessor {
  override onEnd(span: ReadableSpan) {
    for (const key of urlAttributes) {
      const value = span.attributes[key];
      if (typeof value !== "string") continue;

      if (key === "url.query") {
        if (containsSensitiveValue(value)) delete span.attributes[key];
        continue;
      }

      const separator = value.indexOf("?");
      if (separator >= 0 && containsSensitiveValue(value.slice(separator + 1))) {
        span.attributes[key] = value.slice(0, separator);
      }
    }

    super.onEnd(span);
  }
}

export function registerTracing() {
  const sdk = new NodeSDK({
    serviceName: "influeconnect-web",
    spanProcessors: [new SensitiveQueryProcessor({ exporter: new OTLPTraceExporter() })],
    metricReaders: [],
    logRecordProcessors: [],
  });
  sdk.start();
}
