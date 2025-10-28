export default function Loading() {
  return (
    <div className="min-h-screen flex items-center justify-center bg-gray-50">
      <div className="text-center">
        <div className="inline-block animate-spin rounded-full h-12 w-12 border-4 border-red-200 border-t-red-600"></div>
        <h2 className="mt-4 text-xl font-semibold text-gray-900">Betöltés...</h2>
        <p className="mt-2 text-gray-600">Kérjük várjon, amíg betöltjük az oldalt.</p>
      </div>
    </div>
  );
}