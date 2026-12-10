export function validRecipientList(value: string): boolean {
  const addresses = value.split(/[;,]/).map(address => address.trim()).filter(Boolean)
  return addresses.length > 0 && addresses.every(address => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(address))
}

export function shareErrorMessage(reason: unknown, language: 'en' | 'fr'): string {
  const detail = reason instanceof Error ? reason.message : String(reason)
  if (detail.includes('missing connection ACL') || /status["']?\s*:\s*403/i.test(detail))
    return language === 'fr'
      ? 'L’envoi par courriel n’est pas encore autorisé pour votre compte. Contactez l’administrateur de l’application pour activer la connexion de partage.'
      : 'Email sharing is not authorized for your account yet. Contact the app administrator to enable the sharing connection.'
  return language === 'fr'
    ? 'Le courriel n’a pas pu être envoyé. Vérifiez le message et réessayez. Si le problème persiste, contactez l’administrateur.'
    : 'The email could not be sent. Check the message and try again. If the problem continues, contact the app administrator.'
}
