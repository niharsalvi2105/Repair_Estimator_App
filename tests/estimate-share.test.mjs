import test from 'node:test'
import assert from 'node:assert/strict'
import { formatShareMessageHtml, shareErrorMessage, validRecipientList } from '../src/data/estimateShareValidation.ts'

test('share recipients accept valid addresses and reject malformed lists', () => {
  assert.equal(validRecipientList('manager@example.com'), true)
  assert.equal(validRecipientList('first@example.com; second@example.com, third@example.org'), true)
  assert.equal(validRecipientList(''), false)
  assert.equal(validRecipientList('manager@'), false)
  assert.equal(validRecipientList('valid@example.com; invalid'), false)
})

test('share messages preserve paragraphs and bullet formatting as safe email HTML', () => {
  assert.equal(formatShareMessageHtml(
    'Hello,\n\nPlease review:\n• Cost approval\n• Manager review\n\nThank <you> & team'
  ), ' <div>Hello,</div><div><br></div><div>Please review:</div><ul><li>Cost approval</li><li>Manager review</li></ul><div><br></div><div>Thank &lt;you&gt; &amp; team</div>'.trim())
})

test('connection ACL failures hide technical token-exchange details', () => {
  const error = new Error('{"status":403,"message":"missing connection ACL"}')
  const friendly = shareErrorMessage(error, 'en')
  assert.match(friendly, /not authorized/i)
  assert.doesNotMatch(friendly, /token|azure-apihub|f319b62a/i)
})
