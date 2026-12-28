import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

export default defineConfig({
  plugins: [react()],
  // The C# server serves the finished files from its wwwroot folder.
  build: { outDir: "../AgentCompany.Server/wwwroot", emptyOutDir: true, assetsInlineLimit: 0 },
  // While you change the user interface, "npm run dev" sends the API calls to the C# server.
  server: { proxy: { "/api": "http://localhost:5091" } },
});
